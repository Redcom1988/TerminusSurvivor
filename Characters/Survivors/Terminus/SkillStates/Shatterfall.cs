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
        Vector3 leapDirection;
            float maxFallSpeed;
        float launchVerticalSpeed;
        bool fallImpulseApplied;

        public override void OnEnter()
        {
            base.OnEnter();
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Utility);
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostUtility);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            duration = TerminusTuning.ShatterfallLeapDuration;
            maxFallSpeed = 0f;
            fallImpulseApplied = false;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "PreJump", 0.05f);
            TerminusSounds.PlayShatterfallLeap(characterBody, characterBody ? characterBody.corePosition : transform.position);

            // Leap where the player aims. Derive the direction from player to
            // aim point, not aimRay.origin to aim point: a camera ray starts on
            // the shoulder, so using its origin shifted the leap to one side.
            Ray aimRay = GetAimRay();
            Vector3 flatDirection = aimRay.direction;
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < 0.0001f)
                flatDirection = transform.forward;
            flatDirection.y = 0f;
            flatDirection.Normalize();
            // Leap reach follows move speed, and leap height follows jump
            // power. Both are relative to Terminus base stats, so the stock
            // feel stays the same. The size-only jump power bonus is removed
            // first because the size scale is applied to the leap separately.
            float speedScale = 1f;
            float jumpScale = 1f;
            if (characterBody)
            {
                speedScale = Mathf.Clamp(characterBody.moveSpeed / TerminusTuning.BaseMoveSpeed,
                    0.5f, TerminusTuning.ShatterfallMaxSpeedScale);
                float bodySizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
                float sizeJumpPower = TerminusTuning.BaseJumpPower *
                    (1f + (bodySizeScale - 1f) * TerminusTuning.JumpPowerScalePerSize);
                if (sizeJumpPower > 0.01f && characterBody.jumpPower > 0.01f)
                {
                    jumpScale = Mathf.Clamp(characterBody.jumpPower / sizeJumpPower,
                        0.5f, TerminusTuning.ShatterfallMaxJumpScale);
                }
            }
            float leapDistance = 20f * speedScale;
            float targetHeight = 0f;
            RaycastHit hitInfo;
            if (Physics.Raycast(aimRay, out hitInfo, 40f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
            {
                Vector3 toHit = hitInfo.point - transform.position;
                Vector3 flatHit = new Vector3(toHit.x, 0f, toHit.z);
                if (flatHit.sqrMagnitude > 0.01f)
                {
                    leapDistance = Mathf.Min(flatHit.magnitude, leapDistance);
                    flatDirection = flatHit.normalized;
                }
                targetHeight = hitInfo.point.y - transform.position.y;
            }
            leapPoint = transform.position + flatDirection * leapDistance + Vector3.up * targetHeight;
            leapDirection = flatDirection;
            // Face the leap direction at once. Without this the body keeps
            // the last move input direction during the whole leap, so a
            // sideways or backward input makes the model face left.
            FaceDirection(flatDirection, true);
            Log.Debug("Abilities", $"Shatterfall leap dir={flatDirection} aim={aimRay.direction} dist={leapDistance:0.##}");

            if (isAuthority && characterMotor)
            {
                Vector3 to = leapPoint - transform.position;
                Vector3 flat = new Vector3(to.x, 0f, to.z);
                float t = Mathf.Max(0.2f, duration);
                // Mostly upward by default, with a shorter forward hop.
                // Jump power scales the leap height.
                float vertical = Mathf.Max(26f, (to.y + 0.5f * 30f * t * t) / t) * jumpScale *
                    TerminusTuning.ShatterfallHeightFactor;
                float seethingScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
                float forwardFactor = TerminusTuning.ShatterfallForwardFactor;
                // Keep existing horizontal momentum (Wax Quail, slides) and cap it.
                Vector3 existing = characterMotor.velocity;
                existing.y = 0f;
                Vector3 horizontal = flat / t * forwardFactor + existing * TerminusTuning.ShatterfallMomentumCarry;
                float maxHorizontal = TerminusTuning.ShatterfallMaxHorizontalSpeed;
                if (horizontal.sqrMagnitude > maxHorizontal * maxHorizontal)
                    horizontal = horizontal.normalized * maxHorizontal;
                characterMotor.velocity = horizontal + Vector3.up * vertical * seethingScale;
                launchVerticalSpeed = characterMotor.velocity.y;
                characterMotor.Motor?.ForceUnground();
            }
        }

        int animPhase;
        float recoveryTimer;
        float damageCoefficient;
        Vector3 slamPosition;
        bool landedVisually;

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            // Keep the body facing the camera aim for the whole leap and
            // recovery, same as TerminusMainState.
            Vector3 facing = inputBank ? inputBank.aimDirection : leapDirection;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f)
                facing = leapDirection;
            // Keep the body root facing the camera aim while leaping and snap
            // it to aim during the landing recovery, so the view direction
            // matches where the player is aiming when the state ends.
            FaceDirection(facing, slammed);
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
                if (recoveryTimer <= 0f)
                    outer.SetNextStateToMain();
                return;
            }
            if (!landedVisually)
                UpdateLeapAnimation();
            if (!isAuthority)
            {
                // Observers cannot run Slam(), but they still need the landing
                // clip. FallLand exits to Empty by itself.
                if (!landedVisually && fixedAge >= 0.15f && characterMotor &&
                    characterMotor.isGrounded)
                {
                    landedVisually = true;
                    TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                        "FallLand", 0.1f);
                }
                return;
            }
            // Quick drop after the apex, scaled with size so the leap is not
            // floaty when he is big.
            if (characterMotor && fixedAge > 0.15f)
            {
                float scale = TerminusSeethingRage.RangeScaleFactor(characterBody);
                // Extra gravity on the whole arc keeps airtime short at big sizes.
                float extraGravity = 30f * (scale - 1f);
                if (extraGravity > 0f)
                    characterMotor.velocity += Vector3.down * extraGravity * Time.fixedDeltaTime;
                // Shared downward kick at the apex, same as Seismic Cleave.
                if (!fallImpulseApplied && characterMotor.velocity.y <= 0f)
                {
                    fallImpulseApplied = true;
                    characterMotor.velocity += Vector3.down * TerminusTuning.AxeSlamDownImpulse;
                }
                if (characterMotor.velocity.y < 0f)
                    characterMotor.velocity += Vector3.down * 30f * Time.fixedDeltaTime;
            }
            if (characterMotor && characterMotor.velocity.y < 0f)
                maxFallSpeed = Mathf.Max(maxFallSpeed, -characterMotor.velocity.y);
            if (fixedAge >= 0.15f && characterMotor && characterMotor.isGrounded)
                Slam();
        }

        public void RefreshAnimation()
        {
            if (slammed || landedVisually)
            {
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "FallLand", 0.1f);
                return;
            }
            animPhase = 0;
            UpdateLeapAnimation();
        }

        void UpdateLeapAnimation()
        {
            if (!characterMotor)
                return;
            float vertical = characterMotor.velocity.y;
            if (launchVerticalSpeed <= 0f && vertical > 0f)
                launchVerticalSpeed = vertical;
            int phase;
            if (vertical > 0f)
            {
                // Apex starts at 75% of the climb height and runs to the peak.
                // Height fraction f gives speed v = v0 * sqrt(1 - f).
                float fraction = Mathf.Clamp01(TerminusTuning.ShatterfallApexStartHeightFraction);
                float apexSpeed = launchVerticalSpeed * Mathf.Sqrt(Mathf.Max(0f, 1f - fraction));
                phase = vertical > apexSpeed ? 1 : 2;
            }
            else
            {
                phase = 3;
            }
            if (phase == animPhase)
                return;
            animPhase = phase;
            if (phase == 1)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Roll", 0.1f);
            else if (phase == 2)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Apex", 0.03f);
            else
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Slam", 0.1f);
        }

        void FaceDirection(Vector3 direction, bool instant)
        {
            if (!characterDirection)
                return;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return;
            direction.Normalize();
            characterDirection.moveVector = direction;
            if (instant)
                characterDirection.forward = direction;
        }

        void ReduceCooldown(int hits, int kills)
        {
            if (hits <= 0 || !skillLocator || !skillLocator.utility)
                return;
            GenericSkill utility = skillLocator.utility;
            float reduction = TerminusTuning.CrushCooldownPerHit * hits +
                TerminusTuning.CrushCooldownPerKill * kills;
            utility.rechargeStopwatch = Mathf.Min(utility.GetFinalRechargeInterval(),
                utility.rechargeStopwatch + reduction);
            Log.Debug("Abilities", $"Crush hits={hits} kills={kills} cooldown reduction={reduction:0.##}");
        }

        void Slam()
        {
            if (slammed)
                return;
            slammed = true;

            Vector3 position = transform.position;
            // Heavy-style scaling: linear in fall speed, with no damage cap.
            float impactSpeed = Mathf.Max(maxFallSpeed, Mathf.Abs(characterMotor ? characterMotor.velocity.y : 0f));
            float airBonus = Mathf.Clamp01(impactSpeed / 30f);
            float damageCoefficient = TerminusTuning.ShatterfallDamageCoefficient +
                impactSpeed * TerminusTuning.ShatterfallSpeedDamageCoefficient;
            TerminusTalent.Talent talent = TerminusTalent.GetActive(characterBody);
            bool crush = talent == TerminusTalent.Talent.Crush;
            if (crush)
                damageCoefficient *= TerminusTuning.CrushDamageMultiplier;
            this.damageCoefficient = damageCoefficient;
            slamPosition = position;
            // Default hits a body AoE and sends a fault line forward.
            // Crush replaces the line with one big AoE. Both grow with fall speed.
            float radiusScale = Mathf.Clamp(1f + impactSpeed * TerminusTuning.ShatterfallRadiusPerSpeed,
                1f, TerminusTuning.ShatterfallMaxRadiusScale);
            float baseRadius = crush ? TerminusTuning.CrushRadius : TerminusTuning.ShatterfallImpactRadius;
            float radius = baseRadius * radiusScale;
            // Only the Crush talent stuns. The default slam slows and grounds.
            float stunDuration = crush ? TerminusTuning.CrushStun : 0f;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            radius *= sizeScale;
            Log.Debug("Abilities", $"Shatterfall airtime={fixedAge:0.##} impact={impactSpeed:0.##} damage={damageCoefficient:0.##} radius={radius:0.##} crush={crush}");
            // Landing/impact volume follows the fall speed (0-100).
            float verticalMomentum = airBonus * 100f;
            TerminusSounds.PlayShatterfallImpact(characterBody, position, verticalMomentum);
            Networking.NetVfxSpawn.Send(characterBody, 5, 0, position, Quaternion.identity,
                new Vector3(verticalMomentum, 1f, 1f));
            // LoaderGroundSlam expects EffectData.scale to be the blast radius
            // in meters, not a multiplier. Pass the real radius so the ring
            // shows the actual AoE (important for Crush and speed-scaled slams).
            bool empoweredSlam = TerminusAbyssalEmpowering.IsEmpowered(characterBody);
            TerminusEffects.Spawn(empoweredSlam
                    ? TerminusEffects.AbyssalSlamFor(characterBody)
                    : TerminusEffects.ShatterfallImpact,
                position, Quaternion.identity, radius);
            if (crush)
                TerminusEffects.Spawn(TerminusEffects.CrushSlam,
                    position, Quaternion.identity, sizeScale);
            TerminusEffects.SpawnShake(position, (0.3f + 0.6f * airBonus) * 0.8f, 0.25f + 0.3f * airBonus, 25f + 20f * airBonus);
            float groundRadius = Mathf.Max(radius, TerminusTuning.FleetingRadius * sizeScale);
            TerminusFleeting.Apply(characterBody, groundRadius, sizeScale);
            TeamIndex team = characterBody && characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "FallLand", 0.1f);
            recoveryTimer = TerminusTuning.ShatterfallRecovery;
            // Crush follow-up shockwaves are spawned by the server in
            // NetServerActions so client-owned players get them as well.

            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * damageCoefficient *
                    TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody),
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = 1f,
                teamIndex = team,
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
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                stunned++;

                if (crush)
                {
                    SetStateOnHurt setStateOnHurt = health.body.GetComponent<SetStateOnHurt>();
                    if (setStateOnHurt && setStateOnHurt.canBeStunned)
                    {
                        setStateOnHurt.SetStun(stunDuration);
                    }
                    else
                    {
                        // Bosses and other stun-immune enemies get Weaken instead.
                        health.body.AddTimedBuff(RoR2Content.Buffs.Weak,
                            TerminusTuning.CrushWeakenDuration);
                    }

                    CharacterMotor motor = health.body.characterMotor;
                    if (motor)
                    {
                        Vector3 pull = position - health.body.corePosition;
                        pull.y = 0f;
                        if (pull.sqrMagnitude < 0.01f)
                            pull = Vector3.up;
                        pull = (pull.normalized + Vector3.up * 0.35f).normalized;
                        // Pull toward the slam and pop upward like Breaching Fin.
                        motor.ApplyForce(pull * 900f + Vector3.up * TerminusTuning.CrushLaunchForce,
                            true, false);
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

            int totalHits = stunned;
            if (crush)
                ReduceCooldown(stunned, crushKills);

            if (!crush)
            {
                // Fault line: the slam's damage extends forward along a crack,
                // also slowing what it hits.
                Vector3 forward = inputBank ? inputBank.aimDirection : transform.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f)
                    forward = transform.forward;
                forward.y = 0f;
                forward.Normalize();
                int segments = Mathf.Clamp(5 + Mathf.RoundToInt((radiusScale - 1f) * 6f), 5, 12);
                float lineRadius = (4.5f + (radiusScale - 1f) * 3f) * sizeScale;
                float lineSpacing = 3.5f * sizeScale;
                for (int i = 1; i <= segments; i++)
                {
                    Vector3 linePosition = position + forward * (i * lineSpacing);
                    TerminusEffects.Spawn(TerminusEffects.FaultLine, linePosition,
                        Quaternion.LookRotation(forward), sizeScale);
                }

                // Visual segments overlap, so deal one damage instance per enemy
                // across the whole fault line instead of one per segment.
                Vector3 lineEnd = position + forward * (segments * lineSpacing);
                Collider[] lineHits = Physics.OverlapCapsule(position, lineEnd, lineRadius,
                    LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
                System.Collections.Generic.HashSet<HealthComponent> lineDamaged =
                    new System.Collections.Generic.HashSet<HealthComponent>();
                float lineDamage = damageStat * damageCoefficient * 0.5f *
                    TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody);
                bool lineCrit = RollCrit();
                for (int i = 0; i < lineHits.Length; i++)
                {
                    HurtBox hurtBox = lineHits[i] ? lineHits[i].GetComponent<HurtBox>() : null;
                    HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                    if (!health || !health.body || health == healthComponent ||
                        lineDamaged.Contains(health))
                        continue;
                    if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                        continue;
                    if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                        continue;
                    lineDamaged.Add(health);
                    new BlastAttack
                    {
                        attacker = gameObject,
                        inflictor = gameObject,
                        baseDamage = lineDamage,
                        radius = 0.1f,
                        position = health.body.corePosition,
                        procCoefficient = 0.5f,
                        teamIndex = team,
                        falloffModel = BlastAttack.FalloffModel.None,
                        crit = lineCrit,
                        damageType = new DamageTypeCombo(DamageType.Generic,
                            DamageTypeExtended.Generic, DamageSource.Utility),
                        attackerFiltering = AttackerFiltering.NeverHitSelf
                    }.Fire();
                }
                totalHits += lineDamaged.Count;
                Networking.NetServerActions.SendFaultLine(characterBody, position, lineEnd, lineRadius);
            }
            if (isAuthority && TerminusAbyssalEmpowering.IsEmpowered(characterBody))
            {
                float echoRadius = radius * TerminusTuning.AbyssalAftershockRadiusMultiplier;
                Networking.NetServerActions.SendDelayedSphere(characterBody, position, echoRadius,
                    damageStat * damageCoefficient * TerminusTuning.AbyssalFaultLineRepeatDamageFraction *
                    TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody),
                    0.45f, crush);
            }

            Networking.NetServerActions.SendSlam(characterBody, position, radius, stunDuration,
                totalHits, crushKills, crush, false,
                damageStat * damageCoefficient *
                TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody));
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
            // Remote clients do not run Slam(); always clear the full-body
            // layer so the leap/slam pose cannot stay stuck.
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Utility);
            base.OnExit();
        }
    }
}
