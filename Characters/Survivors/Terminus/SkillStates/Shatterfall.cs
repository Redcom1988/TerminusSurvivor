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
                // Leap up more than forward: a high arc, not a dash.
                float vertical = Mathf.Max(18f, (to.y + 0.5f * 30f * t * t) / t);
                characterMotor.velocity = flat / t + Vector3.up * vertical;
                characterMotor.Motor?.ForceUnground();
            }
        }

        int animPhase;

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (slammed)
            {
                // Guarantee the state ends even if the slam threw partway.
                outer.SetNextStateToMain();
                return;
            }
            UpdateLeapAnimation();
            if (!isAuthority)
                return;
            // Slam only on ground contact. The timeout is only a safety net.
            const float MaxAirTime = 2.5f;
            if (fixedAge >= 0.15f && characterMotor && characterMotor.isGrounded)
            {
                Slam();
                return;
            }
            if (fixedAge >= MaxAirTime)
                Slam();
        }

        void UpdateLeapAnimation()
        {
            if (animPhase == 0 && fixedAge >= 0.1f)
            {
                animPhase = 1;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Roll", 0.05f);
            }
            else if (animPhase == 1 && fixedAge >= duration * 0.6f)
            {
                animPhase = 2;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Apex", 0.05f);
            }
            else if (animPhase == 2 && fixedAge >= duration * 0.85f)
            {
                animPhase = 3;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Slam", 0.05f);
            }
        }

        void Slam()
        {
            if (slammed)
                return;
            slammed = true;

            Vector3 position = transform.position;
            TerminusSounds.PlayShatterfallImpact(position);
            TerminusEffects.Spawn(TerminusEffects.ShatterfallImpact, position, Quaternion.identity);
            TerminusFleeting.Apply(characterBody, TerminusTuning.FleetingRadius);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "FallLand", 0.05f);
            TerminusTalent.Talent talent = TerminusTalent.GetActive(characterBody);
            bool crush = talent == TerminusTalent.Talent.Crush;
            float stunDuration = crush ? TerminusTuning.CrushStun : TerminusTuning.ShatterfallStun;

            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * TerminusTuning.ShatterfallDamageCoefficient,
                baseForce = 0f,
                radius = TerminusTuning.ShatterfallRadius,
                position = position,
                procCoefficient = 1f,
                teamIndex = GetTeam(),
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Utility),
                crit = RollCrit()
            }.Fire();

            int hitCount = result.hitCount;

            Collider[] overlaps = Physics.OverlapSphere(position, TerminusTuning.ShatterfallRadius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            int stunned = 0;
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

                SetStateOnHurt setStateOnHurt = health.body.GetComponent<SetStateOnHurt>();
                if (setStateOnHurt)
                    setStateOnHurt.SetStun(stunDuration);

                if (crush)
                {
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
                }
            }

            if (NetworkServer.active && healthComponent && characterBody)
            {
                int barrierEnemies = Mathf.Max(hitCount, stunned);
                float barrierFraction = Mathf.Min(
                    barrierEnemies * TerminusTuning.ShatterfallBarrierPerEnemy,
                    TerminusTuning.ShatterfallBarrierCap);
                if (barrierFraction > 0f)
                    healthComponent.AddBarrier(characterBody.maxHealth * barrierFraction);
            }

            Log.Debug("Abilities", $"Shatterfall hitCount={hitCount} stunned={stunned} crush={crush}");
            outer.SetNextStateToMain();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }

        // Shatterfall interrupts every other ability. Unfinished Death is a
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
