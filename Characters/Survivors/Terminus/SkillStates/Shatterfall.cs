using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Utility: a long fast leap that ends in a slam. Stuns, grants barrier,
    /// and with the Crush talent pulls enemies in for extra damage.
    /// </summary>
    public class Shatterfall : BaseSkillState
    {
        float duration;
        bool slammed;
        Vector3 leapPoint;

        public override void OnEnter()
        {
            base.OnEnter();
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Utility);
            InterruptOtherActions();
            duration = TerminusTuning.ShatterfallLeapDuration;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "PreJump", 0.05f);
            TerminusSounds.PlayShatterfallLeap(characterBody ? characterBody.corePosition : transform.position);

            Ray aimRay = GetAimRay();
            leapPoint = aimRay.origin + aimRay.direction * 20f;
            RaycastHit hitInfo;
            if (Physics.Raycast(aimRay, out hitInfo, 40f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                leapPoint = hitInfo.point;

            if (isAuthority && characterMotor)
            {
                Vector3 to = leapPoint - transform.position;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                float t = Mathf.Max(0.2f, duration);
                // Mostly upward by default, with a shorter forward hop.
                float vertical = Mathf.Max(26f, (to.y + 0.5f * 30f * t * t) / t);
                characterMotor.velocity = flat / t * 0.45f + Vector3.up * vertical;
                characterMotor.Motor?.ForceUnground();
            }
        }

        int animPhase;
        float recoveryTimer;
        float damageCoefficient;
        Vector3 slamPosition;
        bool crushSlam;
        int shockwavesFired;
        float recoveryStart;

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (slammed)
            {
                // Short recovery lock after the slam, then back to main.
                if (characterMotor)
                {
                    Vector3 velocity = characterMotor.velocity;
                    velocity.x = 0f;
                    velocity.z = 0f;
                    characterMotor.velocity = velocity;
                }
                recoveryTimer -= Time.fixedDeltaTime;
                UpdateCrushShockwaves();
                if (recoveryTimer <= 0f)
                    outer.SetNextStateToMain();
                return;
            }
            UpdateLeapAnimation();
            if (!isAuthority)
                return;
            // Quick drop after the apex, so the arc reads as a leap and a fall.
            if (characterMotor && fixedAge > 0.15f && characterMotor.velocity.y < 0f)
                characterMotor.velocity += Vector3.down * 30f * Time.fixedDeltaTime;
            if (fixedAge >= 0.15f && characterMotor && characterMotor.isGrounded)
                Slam();
        }

        void UpdateLeapAnimation()
        {
            if (!characterMotor)
                return;
            float vertical = characterMotor.velocity.y;
            int phase = vertical > 3f ? 1 : (vertical > -3f ? 2 : 3);
            if (phase == animPhase)
                return;
            animPhase = phase;
            if (phase == 1)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Roll", 0.1f);
            else if (phase == 2)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Apex", 0.1f);
            else
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Slam", 0.1f);
        }

        void ReduceCooldown(int kills)
        {
            if (kills <= 0 || !skillLocator || !skillLocator.utility)
                return;
            GenericSkill utility = skillLocator.utility;
            float reduction = TerminusTuning.CrushCooldownPerKill * kills;
            utility.rechargeStopwatch = Mathf.Min(utility.GetFinalRechargeInterval(),
                utility.rechargeStopwatch + reduction);
            Log.Debug("Abilities", $"Crush kills={kills} cooldown reduction={reduction:0.##}");
        }

        void UpdateCrushShockwaves()
        {
            if (!crushSlam || !isAuthority)
                return;
            float elapsed = recoveryStart - recoveryTimer;
            if (shockwavesFired == 0 && elapsed >= 0.8f)
            {
                shockwavesFired = 1;
                FireShockwave(0.8f, 0.5f);
            }
            else if (shockwavesFired == 1 && elapsed >= 1.6f)
            {
                shockwavesFired = 2;
                FireShockwave(0.55f, 0.35f);
            }
        }

        // Crush follow-ups: Stone Golem shockwaves that damage and knock back,
        // with no status effect.
        void FireShockwave(float radiusScale, float damageScale)
        {
            TerminusEffects.Spawn(TerminusEffects.GolemShockwave, slamPosition, Quaternion.identity);
            new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * damageCoefficient * damageScale,
                baseForce = 1200f,
                radius = TerminusTuning.CrushRadius * radiusScale,
                position = slamPosition,
                procCoefficient = TerminusTuning.CrushShockwaveProcCoefficient,
                teamIndex = GetTeam(),
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Utility),
                crit = RollCrit()
            }.Fire();
            Log.Debug("Abilities", $"Crush shockwave radiusScale={radiusScale:0.##} damageScale={damageScale:0.##}");
        }

        void Slam()
        {            if (slammed)
                return;
            slammed = true;

            Vector3 position = transform.position;
            // Vertical momentum at impact drives the boost, not airtime.
            float impactSpeed = Mathf.Abs(characterMotor ? characterMotor.velocity.y : 0f);
            float airBonus = Mathf.Clamp01(impactSpeed / 30f);
            float damageCoefficient = TerminusTuning.ShatterfallDamageCoefficient * (1f + airBonus);
            this.damageCoefficient = damageCoefficient;
            slamPosition = position;
            TerminusTalent.Talent talent = TerminusTalent.GetActive(characterBody);
            bool crush = talent == TerminusTalent.Talent.Crush;
            // Default hits a small body AoE and sends a fault line forward.
            // Crush replaces the line with one big AoE.
            float radius = crush
                ? TerminusTuning.CrushRadius
                : TerminusTuning.ShatterfallImpactRadius * (1f + 0.5f * airBonus);
            float stunDuration = crush ? TerminusTuning.CrushStun : TerminusTuning.ShatterfallStun;
            radius *= TerminusSeethingRage.ScaleFactor(characterBody);
            Log.Debug("Abilities", $"Shatterfall airtime={fixedAge:0.##} damage={damageCoefficient:0.##} radius={radius:0.##} crush={crush}");
            TerminusSounds.PlayShatterfallImpact(position);
            TerminusEffects.Spawn(crush ? TerminusEffects.CrushSlam : TerminusEffects.ShatterfallImpact,
                position, Quaternion.identity);
            TerminusEffects.SpawnShake(position, (0.3f + 0.6f * airBonus) * 0.8f, 0.25f + 0.3f * airBonus, 25f + 20f * airBonus);
            TerminusFleeting.Apply(characterBody, TerminusTuning.FleetingRadius);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "FallLand", 0.1f);
            recoveryTimer = crush ? 1.8f : TerminusTuning.ShatterfallRecovery;
            recoveryStart = recoveryTimer;
            crushSlam = crush;

            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * damageCoefficient,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = 1f,
                teamIndex = GetTeam(),
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Utility),
                crit = RollCrit()
            }.Fire();

            int hitCount = result.hitCount;

            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            int stunned = 0;
            int crushKills = 0;
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || health == healthComponent || seen.Contains(health))
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, GetTeam()))
                    continue;
                seen.Add(health);
                stunned++;

                if (crush)
                {
                    SetStateOnHurt setStateOnHurt = health.body.GetComponent<SetStateOnHurt>();
                    if (setStateOnHurt)
                        setStateOnHurt.SetStun(stunDuration);

                    if (TerminusBuffs.Crushed)
                        health.body.AddTimedBuff(TerminusBuffs.Crushed, stunDuration);

                    CharacterMotor motor = health.body.characterMotor;
                    if (motor)
                    {
                        Vector3 pull = position - health.body.corePosition;
                        pull.y = 0f;
                        if (pull.sqrMagnitude < 0.01f)
                            pull = Vector3.up;
                        pull = (pull.normalized + Vector3.up * 0.35f).normalized;
                        motor.ApplyForce(pull * 900f, true, false);
                    }

                    health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
                }
                else
                {
                    health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
                }

                if (crush && (!health.alive || health.health <= 0f))
                    crushKills++;
            }

            if (crush)
                ReduceCooldown(crushKills);

            void ApplySlow(Vector3 center, float slowRadius, float slowDuration)
            {
                Collider[] slowOverlaps = Physics.OverlapSphere(center, slowRadius,
                    LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
                System.Collections.Generic.HashSet<HealthComponent> hit =
                    new System.Collections.Generic.HashSet<HealthComponent>();
                for (int i = 0; i < slowOverlaps.Length; i++)
                {
                    HurtBox hurtBox = slowOverlaps[i] ? slowOverlaps[i].GetComponent<HurtBox>() : null;
                    HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                    if (!health || !health.body || health == healthComponent || hit.Contains(health))
                        continue;
                    if (!FriendlyFireManager.ShouldSplashHitProceed(health, GetTeam()))
                        continue;
                    hit.Add(health);
                    health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, slowDuration);
                }
            }

            if (!crush && NetworkServer.active)
            {
                // Fault line: the slam's damage extends forward along a crack,
                // also slowing what it hits.
                Vector3 forward = inputBank ? inputBank.aimDirection : transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    forward = transform.forward;
                forward.y = 0f;
                forward.Normalize();
                int segments = 3 + Mathf.RoundToInt(airBonus * 2f);
                float lineRadius = 3f + airBonus * 2f;
                for (int i = 1; i <= segments; i++)
                {
                    Vector3 linePosition = position + forward * (i * 6f);
                    TerminusEffects.Spawn(TerminusEffects.FaultLine, linePosition,
                        Quaternion.LookRotation(forward));
                    new BlastAttack
                    {
                        attacker = gameObject,
                        inflictor = gameObject,
                        baseDamage = damageStat * damageCoefficient * 0.5f,
                        baseForce = 0f,
                        radius = lineRadius,
                        position = linePosition,
                        procCoefficient = 0.5f,
                        teamIndex = GetTeam(),
                        falloffModel = BlastAttack.FalloffModel.None,
                        damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Utility),
                        crit = RollCrit()
                    }.Fire();
                    ApplySlow(linePosition, lineRadius + 1f, 3f);
                }
            }

            TerminusApoptosis.AddFromHit(characterBody, TerminusTuning.SeethingRageHitGain * stunned);

        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }

        // Shatterfall interrupts every other ability. Reanimate is a
        // passive timer on the body, not a skill, so it is untouched.
        void InterruptOtherActions()
        {
            if (!isAuthority || !skillLocator)
                return;
            GenericSkill[] slots = { skillLocator.primary, skillLocator.secondary, skillLocator.special };
            for (int i = 0; i < slots.Length; i++)
            {
                GenericSkill skill = slots[i];
                if (!skill || !skill.skillDef)
                    continue;
                EntityStateMachine machine = EntityStateMachine.FindByCustomName(
                    gameObject, skill.skillDef.activationStateMachineName);
                if (machine && machine != outer)
                    machine.SetNextStateToMain();
            }
        }

        public override void OnExit()
        {
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Utility);
            base.OnExit();
        }
    }
}
