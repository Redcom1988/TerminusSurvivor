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
        Vector3 baseModelPosition;
        float baseFeetY;
        CapsuleCollider[] hurtboxCapsules;
        float[] baseCapsuleHeights;
        float[] baseCapsuleRadii;
        CameraTargetParams cameraTarget;
        Transform cameraPivot;
        Vector3 basePivotPosition;
        Vector3 baseCameraPosition;
        float basePivotOffset;
        bool captured;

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
            return apoptosis
                ? 1f + (apoptosis.apoptosis / 100f) * TerminusTuning.SeethingRageScalePerPercent
                : 1f;
        }

        float ModelFeetY()
        {
            SkinnedMeshRenderer[] renderers = body ? body.GetComponentsInChildren<SkinnedMeshRenderer>(true) : null;
            if (renderers == null || renderers.Length == 0)
                return 0f;
            float min = float.MaxValue;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i])
                    min = Mathf.Min(min, renderers[i].bounds.min.y);
            }
            return min == float.MaxValue ? 0f : min;
        }

        void CaptureBase()
        {
            captured = true;
            Transform model = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (model)
                baseModelScale = model.localScale;
            if (model)
                baseModelPosition = model.localPosition;
            baseFeetY = ModelFeetY();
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
            Transform model = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (model)
            {
                model.localScale = baseModelScale;
                model.localPosition = baseModelPosition;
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

            float percent = apoptosis.apoptosis / 100f;
            float scale = 1f + percent * TerminusTuning.SeethingRageScalePerPercent;
            Transform modelTransform = body.modelLocator ? body.modelLocator.modelTransform : null;
            if (modelTransform)
            {
                modelTransform.localScale = baseModelScale * scale;
                // Keep the feet on the ground instead of scaling from the pivot.
                Physics.SyncTransforms();
                float feetDelta = ModelFeetY() - baseFeetY;
                modelTransform.position -= Vector3.up * feetDelta;
            }
            if (hurtboxCapsules != null)
            {
                for (int i = 0; i < hurtboxCapsules.Length; i++)
                {
                    hurtboxCapsules[i].height = baseCapsuleHeights[i] * scale;
                    hurtboxCapsules[i].radius = baseCapsuleRadii[i] * scale;
                }
            }

            // Camera follows the growth: higher pivot, further back.
            float cameraFactor = scale - 1f;
            if (cameraPivot)
                cameraPivot.localPosition = basePivotPosition + Vector3.up * (cameraFactor * 2f);
            if (cameraTarget && cameraTarget.cameraParams)
            {
                cameraTarget.cameraParams.data.idealLocalCameraPos.value =
                    baseCameraPosition + new Vector3(0f, 0f, -6f) * cameraFactor;
                cameraTarget.cameraParams.data.pivotVerticalOffset.value =
                    basePivotOffset + cameraFactor * 2f;
            }
        }
    }
}
