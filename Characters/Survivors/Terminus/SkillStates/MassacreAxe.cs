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
    /// M1: a wide 180 degree axe swing. Steps in toward the target, grants
    /// barrier on hit, feeds Calamity Charges, and forces flyers down.
    /// </summary>
    public class MassacreAxe : BaseSkillState
    {
        float duration;
        float swingEnd;
        float hitAge;
        bool hasHit;
        bool comboFinisher;
        bool completed;

        public override void OnEnter()
        {
            base.OnEnter();
            ApplyOverchargeCost();
            // Remote copies receive comboFinisher from OnDeserialize and must not
            // advance their own combo counter.
            if (string.IsNullOrEmpty(axeClip))
            {
                axeClip = TerminusModelAnimator.NextAxe(characterBody);
                comboFinisher = axeClip == "Shoot2";
            }
            // The combo finisher is faster, with a shorter grace, but the grace
            // after it is the normal one. Fleeting removes item attack speed, so
            // only real attack speed (Undying, Seething Rage) speeds the swing.
            float attackSpeed = Mathf.Max(0.01f, attackSpeedStat);
            duration = (TerminusTuning.AxeDuration *
                (comboFinisher ? TerminusTuning.ComboFinisherDurationMultiplier : 1f) +
                TerminusTuning.AxeGrace *
                (comboFinisher ? TerminusTuning.ComboFinisherGraceMultiplier : 1f)) / attackSpeed;
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Primary,
                duration * TerminusTuning.AxeCancelWindowFraction);
            swingEnd = TerminusTuning.AxeSwingFraction * duration;
            hitAge = swingEnd * 0.35f;
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", axeClip, 0.1f);
            // fire_01 has a startup delay; fire_02 does not.
            feedbackDelay = (comboFinisher ? 0f : TerminusTuning.AxeFeedbackDelay) / attackSpeed;
            if (feedbackDelay <= 0f)
                PlaySwingFeedback();
        }

        float feedbackDelay;
        string axeClip;

        public override void OnSerialize(UnityEngine.Networking.NetworkWriter writer)
        {
            base.OnSerialize(writer);
            writer.Write(comboFinisher);
        }

        public override void OnDeserialize(UnityEngine.Networking.NetworkReader reader)
        {
            base.OnDeserialize(reader);
            comboFinisher = reader.ReadBoolean();
            axeClip = comboFinisher ? "Shoot2" : "Shoot";
        }

        public void RefreshAnimation()
        {
            if (!string.IsNullOrEmpty(axeClip))
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", axeClip, 0.1f);
        }

        void PlaySwingFeedback()
        {
            // Every machine hears the local swing sound. Only the owner spawns
            // the VFX and relays it, so the other copies cannot duplicate it.
            TerminusSounds.PlayAxeSwing(characterBody, characterBody ? characterBody.corePosition : transform.position);
            if (!isAuthority)
                return;
            // Visual only: a red slash while the Rage damage boost is active.
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            GameObject swingEffect = TerminusEffects.AxeSwingFor(characterBody, rage && rage.RageBonus > 0f);
            // Spawn the disc in front of the body. Attaching it to the animated
            // hand bone made it scale with the rig and drift with the swing.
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

        public override void FixedUpdate()
        {
            base.FixedUpdate();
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
                DoHit();
            }

            if (fixedAge >= duration)
            {
                completed = true;
                outer.SetNextStateToMain();
            }
        }

        public override void OnExit()
        {
            // A cancelled swing drops the combo back to fire_01.
            if (!completed && isAuthority)
                TerminusModelAnimator.ResetCombo(characterBody);
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Primary);
            base.OnExit();
        }

        void ApplyOverchargeCost()
        {
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostPrimary);
        }

        Vector3 GetCrosshairAimPoint(Vector3 fallback)
        {
            float extraDistance;
            Ray aimRay = CameraRigController.ModifyAimRayIfApplicable(GetAimRay(), gameObject, out extraDistance);
            const float maxDistance = 60f;
            Vector3 point = aimRay.origin + aimRay.direction * maxDistance;
            RaycastHit[] hits = Physics.RaycastAll(aimRay, maxDistance,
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
            if (bestDistance == float.MaxValue)
                return aimRay.origin + aimRay.direction * maxDistance;
            return point;
        }

        Vector3 DirectionToAimPoint(Vector3 origin, Vector3 aimPoint, Vector3 cameraDirection,
            Vector3 fallback)
        {
            Vector3 direction = aimPoint - origin;
            if (direction.sqrMagnitude < 0.04f ||
                Vector3.Dot(direction.normalized, cameraDirection) < 0f)
                direction = cameraDirection;
            if (direction.sqrMagnitude < 0.0001f)
                direction = fallback;
            return direction.normalized;
        }

        void DoHit()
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

            // Both the melee arc and the beam aim at the same crosshair hit
            // point, each from its own spawn origin. This keeps the beam
            // aligned with the camera instead of reusing a direction computed
            // from a different point.
            Ray cameraRay = CameraRigController.ModifyAimRayIfApplicable(GetAimRay(), gameObject, out _);
            Vector3 aimPoint = GetCrosshairAimPoint(origin + flatForward * 10f);
            Vector3 cameraDirection = cameraRay.direction.sqrMagnitude > 0.0001f
                ? cameraRay.direction.normalized : flatForward;
            Vector3 aimForward = DirectionToAimPoint(origin, aimPoint, cameraDirection, flatForward);

            // Short step toward the target so kiting enemies stay in range.
            if (characterMotor)
                characterMotor.velocity += flatForward * 3f;
            if (isAuthority && TerminusAbyssalEmpowering.IsEmpowered(characterBody))
            {
                Transform beamHand = TerminusModelAnimator.FindChild(characterBody, "SwingRight") ??
                    TerminusModelAnimator.FindBone(characterBody, "r_hand");
                Vector3 beamOrigin = beamHand ? beamHand.position
                    : (characterBody ? characterBody.corePosition + Vector3.up * 0.3f : origin);
                Vector3 beamDirection = DirectionToAimPoint(beamOrigin, aimPoint,
                    cameraDirection, aimForward);
                Log.Debug("Abilities", $"Abyssal beam aim point={aimPoint} origin={beamOrigin} dir={beamDirection}");
                Projectiles.FireAbyssalBeam(characterBody, beamOrigin, beamDirection,
                    TerminusTuning.AbyssalAxeBeamDamageCoefficient);
            }
            TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
            TeamIndex team = characterBody && characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;

            // Front hemisphere of AxeRadius around the aim origin. A cone or
            // horn narrows near the body and above/below; this rounded front
            // keeps nearby and vertical targets easy to hit while still
            // rejecting enemies behind the aim direction.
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

                // BlastAttack reports client damage to the server automatically.
                // Hit effects ride that damage packet via modded damage types.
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
                TerminusEffects.Spawn(TerminusEffects.AxeImpactFor(characterBody), health.body.corePosition,
                    Quaternion.LookRotation((health.body.corePosition - origin).normalized, Vector3.up));
                TerminusEffects.SpawnShake(health.body.corePosition, 1.2f, 0.25f, 60f);

                // Optimistic local charges keep the owner's HUD responsive;
                // the server applies the authoritative copy from NetServerActions.
                if (!NetworkServer.active && charges && chargeHits < TerminusTuning.AxeChargeHitsPerSwingCap)
                {
                    chargeHits++;
                    charges.AddCharge(TerminusTuning.AxeChargeFractionPerHit);
                }
            }

            Log.Debug("Abilities", $"Axe hits={swingHits} chargeHits={chargeHits} scale={seethingScale:0.##} " +
                $"server={NetworkServer.active} authority={isAuthority}");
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
            // Higher than the skill's own priority, so holding the button cannot
            // re-interrupt this state every frame (which spammed the swing sound).
            return InterruptPriority.PrioritySkill;
        }
    }
}
