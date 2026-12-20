using EntityStates;
using R2API;
using RoR2;
using System.Collections.Generic;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Primary: three-hit axe combo. Swing 1 uses fire_01, swing 2
    /// uses fire_02, and the third press always hops forward into a high-damage
    /// AoE slam using the existing Shatterfall full-body clips.
    /// </summary>
    public class SeismicCleave : BaseSkillState
    {
        float duration;
        float swingEnd;
        float hitAge;
        float feedbackDelay;
        bool hasHit;
        bool completed;
        bool comboFinisher;
        bool slam;
        string clipName;

        float windup;
        float launchTime;
        float recoveryTimer;
        bool launched;
        bool landed;
        int animPhase;
        Vector3 hopVelocity;
        float hangTime;

        /// <summary>True from slam windup through recovery: movement input is locked.</summary>
        public bool LockMovement
        {
            get { return slam; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostPrimary);
            if (string.IsNullOrEmpty(clipName))
            {
                clipName = TerminusModelAnimator.NextCleave(characterBody);
                slam = clipName == "Slam";
                comboFinisher = clipName == "Shoot2";
            }
            if (slam)
                BeginSlam();
            else
                BeginSwing();
        }

        public override void OnSerialize(NetworkWriter writer)
        {
            base.OnSerialize(writer);
            writer.Write(slam);
            writer.Write(comboFinisher);
        }

        public override void OnDeserialize(NetworkReader reader)
        {
            base.OnDeserialize(reader);
            slam = reader.ReadBoolean();
            comboFinisher = reader.ReadBoolean();
            clipName = slam ? "Slam" : (comboFinisher ? "Shoot2" : "Shoot");
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!slam)
            {
                if (feedbackDelay > 0f)
                {
                    feedbackDelay -= Time.fixedDeltaTime;
                    if (feedbackDelay <= 0f)
                        PlaySwingFeedback();
                }
                if (!isAuthority)
                    return;
                if (!hasHit && fixedAge >= hitAge)
                {
                    hasHit = true;
                    DoSwingHit();
                }
                if (fixedAge >= duration)
                {
                    completed = true;
                    outer.SetNextStateToMain();
                }
                return;
            }

            // Slam animation phases run on every copy.
            if (animPhase == 0 && fixedAge >= windup)
            {
                animPhase = 1;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Roll", 0.05f);
            }
            if (animPhase == 1 && fixedAge >= windup + TerminusTuning.AxeSlamAirDuration * 0.5f)
            {
                animPhase = 2;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Apex", 0.05f);
            }
            if (animPhase == 2 && fixedAge >= windup + TerminusTuning.AxeSlamAirDuration * 0.8f)
            {
                animPhase = 3;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Slam", 0.08f);
            }
            if (!isAuthority)
                return;

            if (!launched && fixedAge >= windup)
            {
                launched = true;
                launchTime = fixedAge;
                LaunchHop();
            }
            if (launched && !landed)
            {
                float elapsed = fixedAge - launchTime;
                float gravity = hopVelocity.y > 0f ? 30f : 60f;
                hopVelocity.y -= gravity * Time.fixedDeltaTime;
                if (characterMotor)
                {
                    // Re-assert our own hop velocity every physics step so
                    // CharacterMotor air control and ground stick cannot kill it.
                    characterMotor.disableAirControlUntilCollision = true;
                    characterMotor.moveDirection = Vector3.zero;
                    characterMotor.velocity = hopVelocity;
                }
                bool touchedGround = elapsed >= 0.12f && characterMotor &&
                    characterMotor.isGrounded && hopVelocity.y < 0f;
                if (touchedGround || elapsed >= hangTime)
                    Land();
            }
            if (landed)
            {
                recoveryTimer -= Time.fixedDeltaTime;
                if (recoveryTimer <= 0f)
                {
                    completed = true;
                    TerminusModelAnimator.ResetCombo(characterBody);
                    outer.SetNextStateToMain();
                }
            }
        }

        public void RefreshAnimation()
        {
            if (!slam)
            {
                if (!string.IsNullOrEmpty(clipName))
                    TerminusModelAnimator.Play(characterBody, "Gesture, Override", clipName, 0.1f);
                return;
            }
            if (landed)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "FallLand", 0.1f);
            else if (animPhase >= 3)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Slam", 0.08f);
            else if (animPhase == 2)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Apex", 0.05f);
            else if (animPhase == 1)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Roll", 0.05f);
            else
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "PreJump", 0.05f);
        }

        void BeginSwing()
        {
            float attackSpeed = Mathf.Max(0.01f, attackSpeedStat);
            duration = (TerminusTuning.AxeDuration *
                (comboFinisher ? TerminusTuning.ComboFinisherDurationMultiplier : 1f) +
                TerminusTuning.AxeGrace *
                (comboFinisher ? TerminusTuning.ComboFinisherGraceMultiplier : 1f)) /
                attackSpeed * TerminusTuning.SeismicCleaveSwingDurationMultiplier;
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Primary,
                duration * TerminusTuning.AxeCancelWindowFraction);
            swingEnd = TerminusTuning.AxeSwingFraction * duration;
            hitAge = swingEnd * 0.35f;
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", clipName, 0.1f);
            feedbackDelay = (comboFinisher ? 0f : TerminusTuning.AxeFeedbackDelay) / attackSpeed;
            if (feedbackDelay <= 0f)
                PlaySwingFeedback();
        }

        void BeginSlam()
        {
            float attackSpeed = Mathf.Max(0.01f, attackSpeedStat);
            windup = TerminusTuning.AxeSlamWindupDuration / attackSpeed;
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Primary, 999f);
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Empty", 0.05f);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "PreJump", 0.05f);
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                characterMotor.velocity = Vector3.zero;
            }
            Log.Debug("Abilities", $"Seismic Cleave slam windup={windup:0.##}");
        }

        void LaunchHop()
        {
            if (!characterMotor)
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            Vector3 feet = transform.position;
            Vector3 forward = inputBank ? inputBank.aimDirection : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            float distance = TerminusTuning.AxeSlamHopDistance * sizeScale;
            RaycastHit wallHit;
            if (Physics.Raycast(feet + Vector3.up * 0.8f, forward, out wallHit,
                distance + 0.8f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, wallHit.distance - 0.8f);

            Vector3 target = feet + forward * distance;
            RaycastHit groundHit;
            if (Physics.Raycast(target + Vector3.up * 3f, Vector3.down, out groundHit,
                14f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                target = groundHit.point;
            else
                target = feet;

            float air = Mathf.Max(0.2f, TerminusTuning.AxeSlamAirDuration);
            Vector3 flat = target - feet;
            flat.y = 0f;
            float vertical = Mathf.Max(10.5f,
                (target.y - feet.y + 0.5f * 30f * air * air) / air);
            // Integrate the short arc ourselves: 30 gravity rising, 60 falling.
            float riseHeight = vertical * vertical / 60f;
            hangTime = vertical / 30f + Mathf.Sqrt(2f * riseHeight / 60f);
            Vector3 horizontal = flat / Mathf.Max(0.1f, hangTime);
            hopVelocity = horizontal + Vector3.up * vertical;
            characterMotor.moveDirection = Vector3.zero;
            characterMotor.disableAirControlUntilCollision = true;
            characterMotor.velocity = hopVelocity;
            characterMotor.Motor?.ForceUnground();
            Log.Debug("Abilities", $"Seismic Cleave hop distance={flat.magnitude:0.##} hang={hangTime:0.##} " +
                $"vertical={vertical:0.##} forward={forward}");
        }

        void Land()
        {
            if (landed)
                return;
            landed = true;
            if (characterMotor)
            {
                characterMotor.disableAirControlUntilCollision = false;
                characterMotor.moveDirection = Vector3.zero;
                characterMotor.velocity = Vector3.zero;
            }
            float attackSpeed = Mathf.Max(0.01f, attackSpeedStat);
            recoveryTimer = TerminusTuning.AxeSlamRecoveryDuration / attackSpeed;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "FallLand", 0.1f);
            DoSlamHit();
        }

        void DoSlamHit()
        {
            if (!characterBody)
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float radius = TerminusTuning.AxeSlamRadius * sizeScale;
            Vector3 position = transform.position;
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack slamHit = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * TerminusTuning.AxeSlamDamageCoefficient,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.AxeSlamProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                crit = RollCrit(),
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Primary),
                attackerFiltering = AttackerFiltering.NeverHitSelf
            };
            slamHit.AddModdedDamageType(TerminusDamageTypes.AxeHit);
            slamHit.AddModdedDamageType(TerminusDamageTypes.AxeSlamHit);
            slamHit.Fire();
            if (!NetworkServer.active)
            {
                // Owner HUD preview only; the server damage event owns the real charge.
                TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
                if (charges)
                {
                    int previewHits = Mathf.Min(CountSlamHits(position, radius, team),
                        TerminusTuning.AxeChargeHitsPerSwingCap);
                    for (int i = 0; i < previewHits; i++)
                        charges.AddCharge(TerminusTuning.AxeChargeFractionPerHit);
                }
            }
            TerminusEffects.Spawn(TerminusEffects.ShatterfallImpact, position,
                Quaternion.identity, radius);
            TerminusEffects.SpawnShake(position, 1.2f, 0.25f, 60f);
            TerminusSounds.PlayAxeImpact(characterBody, position);
            Networking.NetVfxSpawn.Send(characterBody, 4, 0, position,
                Quaternion.identity, Vector3.one);
            Log.Debug("Abilities", $"Seismic Cleave slam radius={radius:0.##} " +
                $"server={NetworkServer.active} authority={isAuthority}");
        }

        int CountSlamHits(Vector3 position, float radius, TeamIndex team)
        {
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<HealthComponent> seen = new HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == healthComponent ||
                    seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
            }
            return seen.Count;
        }

        public override void OnExit()
        {
            if (characterMotor && slam)
                characterMotor.disableAirControlUntilCollision = false;
            if (isAuthority && (slam || !completed))
                TerminusModelAnimator.ResetCombo(characterBody);
            if (slam)
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Primary);
            base.OnExit();
        }

        void PlaySwingFeedback()
        {
            TerminusSounds.PlayAxeSwing(characterBody,
                characterBody ? characterBody.corePosition : transform.position);
            if (!isAuthority)
                return;
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            GameObject swingEffect = TerminusEffects.AxeSwingFor(characterBody, rage && rage.RageBonus > 0f);
            Vector3 forward = characterDirection ? characterDirection.forward : transform.forward;
            float vfxScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            Vector3 mirror = comboFinisher ? Vector3.one : new Vector3(-1f, 1f, 1f);
            Vector3 swingPosition = (characterBody ? characterBody.corePosition : transform.position) +
                forward * (1.2f * vfxScale) + Vector3.up * (0.6f * vfxScale);
            Quaternion swingRotation = Quaternion.LookRotation(Vector3.up, forward) *
                Quaternion.AngleAxis(TerminusTuning.SwingVfxRoll, Vector3.up);
            Transform root = characterBody && characterBody.modelLocator &&
                characterBody.modelLocator.modelBaseTransform
                ? characterBody.modelLocator.modelBaseTransform
                : transform;
            bool raging = rage && rage.RageBonus > 0f;
            Vector3 finalScale = Vector3.Scale(mirror, Vector3.one * vfxScale);
            TerminusEffects.SpawnFollowing(swingEffect ?? TerminusEffects.AxeSwing, root,
                swingPosition, swingRotation, finalScale);
            Networking.NetVfxSpawn.Send(characterBody, 0,
                TerminusEffects.VariantIndex(characterBody, raging),
                swingPosition, swingRotation, finalScale);
            TerminusEffects.SpawnShake(characterBody ? characterBody.corePosition : transform.position,
                0.6f, 0.15f, 40f);
        }

        Vector3 GetCrosshairAimDirection(Vector3 origin, Vector3 fallback)
        {
            float extraDistance;
            Ray aimRay = CameraRigController.ModifyAimRayIfApplicable(GetAimRay(), gameObject, out extraDistance);
            Vector3 point = aimRay.origin + aimRay.direction * 40f;
            RaycastHit[] hits = Physics.RaycastAll(aimRay, 40f,
                LayerIndex.entityPrecise.mask | LayerIndex.world.mask, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance >= bestDistance)
                    continue;
                HurtBox hurtBox = hits[i].collider
                    ? hits[i].collider.GetComponentInParent<HurtBox>() : null;
                if (hurtBox && hurtBox.healthComponent == healthComponent)
                    continue;
                bestDistance = hits[i].distance;
                point = hits[i].point;
            }
            Vector3 direction = point - origin;
            if (direction.sqrMagnitude < 0.04f || Vector3.Dot(direction.normalized, aimRay.direction) < 0f)
                direction = inputBank ? inputBank.aimDirection : fallback;
            if (direction.sqrMagnitude < 0.0001f)
                direction = fallback;
            return direction.normalized;
        }

        void DoSwingHit()
        {
            if (!characterBody)
                return;
            Vector3 origin = transform.position + Vector3.up * 1f;
            Vector3 flatForward = inputBank ? inputBank.aimDirection : transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = transform.forward;
            flatForward.y = 0f;
            flatForward.Normalize();
            Vector3 aimForward = GetCrosshairAimDirection(origin, flatForward);

            if (characterMotor)
                characterMotor.velocity += flatForward * 3f;

            TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
            TeamIndex team = characterBody && characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            float seethingScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float reach = TerminusTuning.AxeRadius * seethingScale;
            Vector3 aimAxis = aimForward.normalized;
            Collider[] overlaps = Physics.OverlapSphere(origin, reach,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<HealthComponent> damaged = new HashSet<HealthComponent>();
            int swingHits = 0;
            int chargeHits = 0;
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || health == healthComponent)
                    continue;
                if (damaged.Contains(health))
                    continue;
                Vector3 to = health.body.corePosition - origin;
                float toDistance = to.magnitude;
                if (toDistance > reach)
                    continue;
                if (toDistance > 0.01f && Vector3.Dot(to / toDistance, aimAxis) < 0f)
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                damaged.Add(health);
                swingHits++;
                BlastAttack axeHit = new BlastAttack
                {
                    attacker = gameObject,
                    inflictor = gameObject,
                    baseDamage = damageStat * TerminusTuning.AxeDamageCoefficient,
                    radius = 0.1f,
                    position = health.body.corePosition,
                    procCoefficient = TerminusTuning.AxeProcCoefficient,
                    teamIndex = team,
                    falloffModel = BlastAttack.FalloffModel.None,
                    crit = RollCrit(),
                    bonusForce = Vector3.up * 20f,
                    damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Primary),
                    attackerFiltering = AttackerFiltering.NeverHitSelf
                };
                axeHit.AddModdedDamageType(TerminusDamageTypes.AxeHit);
                if (comboFinisher)
                    axeHit.AddModdedDamageType(TerminusDamageTypes.AxeComboHit);
                axeHit.Fire();
                TerminusEffects.Spawn(TerminusEffects.AxeImpact, health.body.corePosition,
                    Quaternion.LookRotation((health.body.corePosition - origin).normalized, Vector3.up));
                TerminusEffects.SpawnShake(health.body.corePosition, 1.2f, 0.25f, 60f);
                if (!NetworkServer.active && charges && chargeHits < TerminusTuning.AxeChargeHitsPerSwingCap)
                {
                    chargeHits++;
                    charges.AddCharge(TerminusTuning.AxeChargeFractionPerHit);
                }
            }
            Log.Debug("Abilities", $"Seismic Cleave swing hits={swingHits} chargeHits={chargeHits} " +
                $"scale={seethingScale:0.##} server={NetworkServer.active} authority={isAuthority}");
            if (swingHits > 0)
            {
                Vector3 impactPosition = characterBody ? characterBody.corePosition : transform.position;
                TerminusSounds.PlayAxeImpact(characterBody, impactPosition);
                Networking.NetVfxSpawn.Send(characterBody, 4, 0, impactPosition,
                    Quaternion.identity, Vector3.one);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
