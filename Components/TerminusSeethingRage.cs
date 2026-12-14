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
        HurtBox mainHurtbox;
        CapsuleCollider hurtboxCapsule;
        float baseCapsuleHeight;
        float baseCapsuleRadius;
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

        void CaptureBase()
        {
            captured = true;
            Transform model = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (model)
                baseModelScale = model.localScale;
            mainHurtbox = body ? body.mainHurtBox : null;
            if (mainHurtbox)
            {
                hurtboxCapsule = mainHurtbox.GetComponent<CapsuleCollider>();
                if (hurtboxCapsule)
                {
                    baseCapsuleHeight = hurtboxCapsule.height;
                    baseCapsuleRadius = hurtboxCapsule.radius;
                }
            }
        }

        void RestoreBase()
        {
            if (!captured)
                return;
            Transform model = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (model)
                model.localScale = baseModelScale;
            if (hurtboxCapsule)
            {
                hurtboxCapsule.height = baseCapsuleHeight;
                hurtboxCapsule.radius = baseCapsuleRadius;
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
                modelTransform.localScale = baseModelScale * scale;
            if (hurtboxCapsule)
            {
                hurtboxCapsule.height = baseCapsuleHeight * scale;
                hurtboxCapsule.radius = baseCapsuleRadius * scale;
            }
        }
    }
}
