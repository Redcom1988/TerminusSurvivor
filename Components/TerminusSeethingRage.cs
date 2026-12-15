using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// SeethingRage Rage talent. As Apoptosis rises, Terminus grows (model and
    /// hitbox), loses his speed bonuses, and gains armor and damage. Above
    /// 100% the excess overcharge decays when he stops dealing damage.
    /// </summary>
    public class TerminusSeethingRage : MonoBehaviour
    {
        CharacterBody body;
        TerminusApoptosis apoptosis;
        float lastDamageTime;

        Vector3 baseModelScale;
        CapsuleCollider[] hurtboxCapsules;
        float[] baseCapsuleHeights;
        float[] baseCapsuleRadii;
        CameraTargetParams cameraTarget;
        Transform cameraPivot;
        Vector3 basePivotPosition;
        Vector3 baseCameraPosition;
        float basePivotOffset;
        bool captured;
        bool useNative;
        float baseCurrentScale = 1f;
        float lastRtpc = -1f;
        CapsuleCollider movementCapsule;
        float baseMovementHeight;
        float baseMovementRadius;
        Vector3 baseScalePivotPosition;
        Vector3 baseHurtboxPosition;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            apoptosis = GetComponent<TerminusApoptosis>();
        }

        public static void NotifyHit(CharacterBody body)
        {
            TerminusSeethingRage seethingRage = body ? body.GetComponent<TerminusSeethingRage>() : null;
            if (seethingRage)
                seethingRage.lastDamageTime = Time.time;
        }

        /// <summary>Model and hitbox scale, used to grow attack radii too.</summary>
        public static float ScaleFactor(CharacterBody body)
        {
            if (!body || !TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
                return 1f;
            TerminusApoptosis apoptosis = body.GetComponent<TerminusApoptosis>();
            // Overcharge never grows him past the 100% size.
            return apoptosis
                ? 1f + Mathf.Clamp01(apoptosis.apoptosis / 100f) * TerminusTuning.SeethingRageScalePerPercent
                : 1f;
        }

        Transform ScaleTarget()
        {
            Transform model = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (!model)
                return null;
            Transform pivot = model.Find("TerminusScalePivot");
            return pivot ? pivot : model;
        }

        /// <summary>Overcharged actions cost health that grows with the overcharge.</summary>
        public static void ApplyOverchargeCost(CharacterBody body)
        {
            if (!body)
                return;
            TerminusApoptosis apoptosis = body.GetComponent<TerminusApoptosis>();
            HealthComponent health = body.healthComponent;
            if (!apoptosis || apoptosis.apoptosis <= 100f || !health)
                return;
            float over = Mathf.Clamp01((apoptosis.apoptosis - 100f) / 50f);
            float fraction = TerminusTuning.OverchargeSelfDamageFraction +
                over * TerminusTuning.OverchargeSelfDamageExtraFraction;
            health.TakeDamage(new DamageInfo
            {
                attacker = body.gameObject,
                inflictor = body.gameObject,
                damage = health.fullHealth * fraction,
                position = body.corePosition,
                force = Vector3.zero,
                procCoefficient = 0f,
                damageType = new DamageTypeCombo(DamageType.NonLethal, DamageTypeExtended.Generic, DamageSource.Primary)
            });
            Log.Debug("Passive", $"Overcharge cost {fraction:0.###} of max health.");
        }

        void CaptureBase()
        {
            captured = true;
            baseCurrentScale = body && body._currentScale > 0f ? body._currentScale : 1f;
            Transform model = ScaleTarget();
            if (model)
                baseModelScale = model.localScale;
            Log.Debug("Model", $"Scale target: {(model ? model.name : "none")} " +
                $"localPos={(model ? model.localPosition.ToString() : "none")} " +
                $"localScale={(model ? model.localScale.ToString() : "none")}");
            // Every hurtbox on the body, not just the main one.
            System.Collections.Generic.List<CapsuleCollider> capsules =
                new System.Collections.Generic.List<CapsuleCollider>();
            HurtBox[] hurtboxes = body ? body.GetComponentsInChildren<HurtBox>(true) : null;
            if (hurtboxes != null)
            {
                for (int i = 0; i < hurtboxes.Length; i++)
                {
                    CapsuleCollider capsule = hurtboxes[i].GetComponent<CapsuleCollider>();
                    if (capsule)
                        capsules.Add(capsule);
                }
            }
            hurtboxCapsules = capsules.ToArray();
            baseCapsuleHeights = new float[hurtboxCapsules.Length];
            baseCapsuleRadii = new float[hurtboxCapsules.Length];
            for (int i = 0; i < hurtboxCapsules.Length; i++)
            {
                baseCapsuleHeights[i] = hurtboxCapsules[i].height;
                baseCapsuleRadii[i] = hurtboxCapsules[i].radius;
            }

            // Movement capsule and hurtbox center must grow too, or he still
            // fits through small gaps and effects appear at the old spot.
            movementCapsule = body ? body.GetComponent<CapsuleCollider>() : null;
            if (movementCapsule)
            {
                baseMovementHeight = movementCapsule.height;
                baseMovementRadius = movementCapsule.radius;
            }
            Transform scalePivot = ScaleTarget();
            if (scalePivot)
                baseScalePivotPosition = scalePivot.position;
            if (body && body.mainHurtBox)
                baseHurtboxPosition = body.mainHurtBox.transform.position;

            cameraTarget = body ? body.GetComponent<CameraTargetParams>() : null;
            if (cameraTarget && cameraTarget.cameraParams)
            {
                baseCameraPosition = cameraTarget.cameraParams.data.idealLocalCameraPos.value;
                basePivotOffset = cameraTarget.cameraParams.data.pivotVerticalOffset.value;
            }
            cameraPivot = body ? body.gameObject.transform.Find("CameraPivot") : null;
            if (cameraPivot)
                basePivotPosition = cameraPivot.localPosition;
        }

        void RestoreBase()
        {
            if (!captured)
                return;
            Transform model = ScaleTarget();
            if (model)
            {
                model.localScale = baseModelScale;
            }
            if (hurtboxCapsules != null)
            {
                for (int i = 0; i < hurtboxCapsules.Length; i++)
                {
                    hurtboxCapsules[i].height = baseCapsuleHeights[i];
                    hurtboxCapsules[i].radius = baseCapsuleRadii[i];
                }
            }
            if (cameraPivot)
                cameraPivot.localPosition = basePivotPosition;
            if (cameraTarget && cameraTarget.cameraParams)
            {
                cameraTarget.cameraParams.data.idealLocalCameraPos.value = baseCameraPosition;
                cameraTarget.cameraParams.data.pivotVerticalOffset.value = basePivotOffset;
            }
            if (movementCapsule)
            {
                movementCapsule.height = baseMovementHeight;
                movementCapsule.radius = baseMovementRadius;
            }
            if (body && body.mainHurtBox)
                body.mainHurtBox.transform.position = baseHurtboxPosition;
            if (body)
            {
                body._currentScale = baseCurrentScale;
                body.MarkAllStatsDirty();
            }
            captured = false;
        }

        void FixedUpdate()
        {
            if (!body || !apoptosis)
                return;
            if (!TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
            {
                RestoreBase();
                return;
            }
            if (!captured)
                CaptureBase();

            // Overcharge slowly falls off without damage.
            if (apoptosis.apoptosis > 100f &&
                Time.time - lastDamageTime > TerminusTuning.SeethingRageOverchargeDelay)
                apoptosis.DecayOvercharge(TerminusTuning.SeethingRageOverchargeDecay * Time.fixedDeltaTime);

            float percent = Mathf.Clamp01(apoptosis.apoptosis / 100f);
            float scale = 1f + percent * TerminusTuning.SeethingRageScalePerPercent;
            Transform modelTransform = ScaleTarget();
            useNative = false; // ZetSizeController does not set size; RoR2 computes currentScale from items.
            if (useNative)
            {
                // The game applies currentScale to the model and hurtbox itself.
                body._currentScale = baseCurrentScale * scale;
                body.MarkAllStatsDirty();
                modelTransform = null;
            }
            if (modelTransform)
            {
                // Scaling the feet pivot grows him upward from the ground.
                modelTransform.localScale = baseModelScale * scale;
            }

            // Feed the Wwise TerminusScale game parameter (100 default to 400 max):
            // deeper as he grows.
            float rtpc = Mathf.Lerp(TerminusTuning.TerminusScaleRtpcMin, TerminusTuning.TerminusScaleRtpcMax,
                Mathf.Clamp01((scale - 1f) / 2.2f));
            if (!Mathf.Approximately(rtpc, lastRtpc))
            {
                lastRtpc = rtpc;
                AkSoundEngine.SetRTPCValue("TerminusScale", rtpc);
            }

            if (!useNative && hurtboxCapsules != null)
            {
                for (int i = 0; i < hurtboxCapsules.Length; i++)
                {
                    hurtboxCapsules[i].height = baseCapsuleHeights[i] * scale;
                    hurtboxCapsules[i].radius = baseCapsuleRadii[i] * scale;
                }
            }

            // Collision capsule and hurtbox center grow with the model.
            if (!useNative && movementCapsule)
            {
                movementCapsule.height = baseMovementHeight * scale;
                movementCapsule.radius = baseMovementRadius * scale;
            }
            Transform pivot = ScaleTarget();
            if (!useNative && pivot && body.mainHurtBox)
                body.mainHurtBox.transform.position =
                    baseScalePivotPosition + (baseHurtboxPosition - baseScalePivotPosition) * scale;

            // Camera follows the growth: higher pivot, further back.
            float cameraFactor = scale - 1f;
            if (!useNative && cameraPivot)
                cameraPivot.localPosition = basePivotPosition + Vector3.up * (cameraFactor * 2f);
            if (!useNative && cameraTarget && cameraTarget.cameraParams)
            {
                cameraTarget.cameraParams.data.idealLocalCameraPos.value =
                    baseCameraPosition + new Vector3(0f, 0f, -6f) * cameraFactor;
                cameraTarget.cameraParams.data.pivotVerticalOffset.value =
                    basePivotOffset + cameraFactor * 2f;
            }
        }
    }
}
