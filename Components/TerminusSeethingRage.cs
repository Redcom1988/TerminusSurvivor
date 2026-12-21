using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Seething Rage, following SizeScaler (Bloonjitsu7) and ZetSizeController:
    /// set CharacterBody.desiredScale and let RoR2 run its own scale transition,
    /// which covers the model and the hitbox.
    /// </summary>
    public class TerminusSeethingRage : MonoBehaviour
    {
        CharacterBody body;
        TerminusApoptosis apoptosis;
        float baseDesiredScale = 1f;
        float appliedScale = -1f;
        bool captured;
        float lastScaleDebug;
        CameraTargetParams cameraTarget;
        Transform cameraPivot;
        Vector3 basePivotPosition;
        Vector3 baseCameraPosition;
        float basePivotOffset;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            apoptosis = GetComponent<TerminusApoptosis>();
        }


        // Default Terminus is 30% larger than the original 2.3 scale.
        public const float BaseSizeMultiplier = 1.3f;

        /// <summary>Body scale from the Seething Rage talent only (1 to 2.0).</summary>
        public static float ScaleFactor(CharacterBody body)
        {
            if (!body || !TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
                return 1f;
            TerminusApoptosis apoptosis = body.GetComponent<TerminusApoptosis>();
            return apoptosis
                ? 1f + Mathf.Clamp(apoptosis.apoptosis, 0f, 100f) * TerminusTuning.SeethingRageScalePerPercent
                : 1f;
        }

        /// <summary>
        /// Ability, VFX, and radius scale. Includes the 30% larger base body,
        /// so all ranges grow with the default size as well as Seething Rage.
        /// </summary>
        public static float RangeScaleFactor(CharacterBody body)
        {
            return BaseSizeMultiplier * ScaleFactor(body);
        }

        /// <summary>At 100% Apoptosis, abilities sacrifice fixed health for Rage.</summary>
        public static void ApplyOverchargeCost(CharacterBody body, float costMultiplier = 1f)
        {
            if (!body)
                return;
            // Rage and its health sacrifice belong only to Seething Rage.
            if (!TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
                return;
            TerminusApoptosis apoptosis = body.GetComponent<TerminusApoptosis>();
            HealthComponent health = body.healthComponent;
            if (!apoptosis || apoptosis.apoptosis < 100f || !health)
                return;
            // Owner previews the cost and the server applies it. Remote observer
            // copies must not take local health or set a local Rage bonus.
            if (!NetworkServer.active && !Util.HasEffectiveAuthority(body.gameObject))
                return;
            float fraction = TerminusTuning.OverchargeSelfDamageFraction * costMultiplier *
                TerminusTuning.OverchargeSelfDamageMultiplier;
            health.TakeDamage(new DamageInfo
            {
                attacker = body.gameObject,
                inflictor = body.gameObject,
                damage = TerminusHealth.EffectiveMaxHealth(health) * fraction,
                position = body.corePosition,
                force = Vector3.zero,
                procCoefficient = 0f,
                // True self-damage cost: ignore armor, block, friendly-fire
                // scaling, damage reduction, and one-shot protection. NonLethal
                // keeps the cost from killing the owner.
                damageType = new DamageTypeCombo(
                    DamageType.NonLethal | DamageType.BypassArmor | DamageType.BypassBlock |
                    DamageType.BypassOneShotProtection,
                    DamageTypeExtended.BypassDamageCalculations,
                    DamageSource.Primary)
            });
            Log.Debug("Passive", $"Rage cost {fraction:0.###} of max health.");
            // The sacrificed health becomes a short damage boost.
            TerminusSeethingRage component = body.GetComponent<TerminusSeethingRage>();
            if (component)
            {
                float current = Time.time < component.rageUntil ? component.rageBonus : 0f;
                component.rageBonus = Mathf.Min(TerminusTuning.RageMaxDamageBonusFraction,
                    current + fraction * TerminusTuning.RageDamageBonusPerFullHealthFraction);
                component.rageUntil = Time.time + TerminusTuning.RageDuration;
            }
        }

        float rageBonus;
        float rageUntil;

        public float RageBonus
        {
            get { return Time.time < rageUntil ? rageBonus : 0f; }
        }

        static readonly System.Reflection.PropertyInfo DesiredScaleProperty =
            typeof(CharacterBody).GetProperty("desiredScale",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.PropertyInfo CurrentScaleProperty =
            typeof(CharacterBody).GetProperty("currentScale",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);

        static void SetCurrentScale(CharacterBody body, float value)
        {
            if (!body || CurrentScaleProperty == null)
                return;
            try
            {
                CurrentScaleProperty.SetValue(body, value);
            }
            catch (System.Exception exception)
            {
                Log.Warning("currentScale write failed: " + exception.Message);
            }
        }

        static float GetDesiredScale(CharacterBody body)
        {
            if (!body || DesiredScaleProperty == null)
                return 1f;
            try
            {
                return (float)DesiredScaleProperty.GetValue(body);
            }
            catch (System.Exception exception)
            {
                Log.Warning("desiredScale read failed: " + exception.Message);
                return 1f;
            }
        }

        static void SetDesiredScale(CharacterBody body, float value)
        {
            if (!body || DesiredScaleProperty == null)
                return;
            try
            {
                DesiredScaleProperty.SetValue(body, value);
            }
            catch (System.Exception exception)
            {
                Log.Warning("desiredScale write failed: " + exception.Message);
            }
        }

        void CaptureBase()
        {
            captured = true;
            baseDesiredScale = Mathf.Max(0.1f, GetDesiredScale(body));
            cameraTarget = body ? body.GetComponent<CameraTargetParams>() : null;
            if (cameraTarget && cameraTarget.cameraParams)
            {
                baseCameraPosition = cameraTarget.cameraParams.data.idealLocalCameraPos.value;
                basePivotOffset = cameraTarget.cameraParams.data.pivotVerticalOffset.value;
            }
            cameraPivot = body ? body.gameObject.transform.Find("CameraPivot") : null;
            if (cameraPivot)
                basePivotPosition = cameraPivot.localPosition;
            Log.Debug("Model", $"Seething Rage base desiredScale {baseDesiredScale:0.###}");
        }

        void ApplyCameraScale(float scale)
        {
            if (!cameraTarget || !cameraTarget.cameraParams)
                return;
            // Scale the per-body camera params directly. This avoids IL hooks
            // in CameraModePlayerBasic, so other camera mods and revive camera
            // overrides keep working.
            cameraTarget.cameraParams.data.idealLocalCameraPos.value =
                baseCameraPosition * scale;
            cameraTarget.cameraParams.data.pivotVerticalOffset.value =
                basePivotOffset * scale;
        }

        void RestoreBase()
        {
            if (!captured)
                return;
            SetDesiredScale(body, baseDesiredScale);
            ApplyCameraScale(1f);
            appliedScale = -1f;
            captured = false;
        }

        /// <summary>Re-applies the size during a stat recalculation, after the game rewrites desiredScale.</summary>
        public void ApplyScaleDuringRecalc()
        {
            if (!body || !captured || !TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
                return;
            float target = baseDesiredScale * ScaleFactor(body);
            SetDesiredScale(body, target);
            // The game also writes currentScale directly during recalculation.
            SetCurrentScale(body, target);
        }

        void FixedUpdate()
        {
            if (!body || !apoptosis)
                return;

            // Size is kept on death, so the corpse does not visibly shrink.
            if (!TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
            {
                RestoreBase();
                return;
            }
            if (!captured)
                CaptureBase();


            float scale = ScaleFactor(body);
            float targetScale = baseDesiredScale * scale;
            ApplyCameraScale(scale);
            // Re-apply every tick: the game recomputes desiredScale from items,
            // and fighting it every other frame made him visibly shrink and grow.
            SetDesiredScale(body, targetScale);
            // Pin the visible scale too, in case the transition manager rewrites it.
            if (Mathf.Abs(body.currentScale - targetScale) > 0.01f)
                SetCurrentScale(body, targetScale);
            // Re-apply every tick: sprinting and other states can reset the
            // camera params, which reads as a size change.
            if (Time.time - lastScaleDebug >= 1f)
            {
                lastScaleDebug = Time.time;
                Transform model = body.modelLocator ? body.modelLocator.modelTransform : null;
                Log.Debug("Model", $"Scale debug: desired={GetDesiredScale(body):0.###} current={body.currentScale:0.###} " +
                    $"target={targetScale:0.###} modelScale={(model ? model.lossyScale.y : 0f):0.###} " +
                    $"hurtScale={(body.mainHurtBox ? body.mainHurtBox.transform.lossyScale.y : 0f):0.###}");
            }
            if (!Mathf.Approximately(scale, appliedScale))
            {
                appliedScale = scale;
                Log.Debug("Model", $"Seething Rage scale {scale:0.###} (desiredScale {targetScale:0.###})");
            }
            // TerminusScale is set per sound source in TerminusSounds now.
        }
    }
}
