using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Seething Rage, following ZetSizeController's approach: drive
    /// CharacterBody.currentScale and let the game scale the model and hurtbox,
    /// instead of moving transforms and colliders by hand.
    /// </summary>
    public class TerminusSeethingRage : MonoBehaviour
    {
        CharacterBody body;
        TerminusApoptosis apoptosis;
        float lastDamageTime;
        float lastRtpc = -1f;
        float baseCurrentScale = 1f;
        float appliedScale = -1f;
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

        /// <summary>Scale factor, also used for attack radii and leap height.</summary>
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
            Log.Debug("Model", $"Seething Rage base scale {baseCurrentScale:0.###}");
        }

        void RestoreBase()
        {
            if (!captured)
                return;
            if (body)
            {
                body._currentScale = baseCurrentScale;
                body.MarkAllStatsDirty();
            }
            appliedScale = -1f;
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

            float scale = ScaleFactor(body);
            if (!Mathf.Approximately(scale, appliedScale))
            {
                appliedScale = scale;
                body._currentScale = baseCurrentScale * scale;
                body.MarkAllStatsDirty();
                Log.Debug("Model", $"Seething Rage scale {scale:0.###} (currentScale {body._currentScale:0.###})");
            }

            // Feed the Wwise TerminusScale game parameter (100 default to 400 max).
            float rtpc = Mathf.Lerp(TerminusTuning.TerminusScaleRtpcMin, TerminusTuning.TerminusScaleRtpcMax,
                Mathf.Clamp01((scale - 1f) / 2.2f));
            if (!Mathf.Approximately(rtpc, lastRtpc))
            {
                lastRtpc = rtpc;
                AkSoundEngine.SetRTPCValue("TerminusScale", rtpc);
            }
        }
    }
}
