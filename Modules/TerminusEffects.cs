using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;
using R2API;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Vanilla effect prefabs reused by the Terminus kit. They are already in
    /// the EffectCatalog, so SpawnEffect can transmit them to clients.
    /// </summary>
    internal static class TerminusEffects
    {
        internal static GameObject AxeImpact;
        internal static GameObject AxeSwing;
        internal static GameObject ShatterfallImpact;
        internal static GameObject BlastExplosion;
        internal static GameObject BlastTracer;
        internal static GameObject FootstepDust;
        internal static GameObject MuzzleFlash;
        internal static GameObject SiphonRaise;
        internal static GameObject SiphonRaiseAbominable;
        internal static GameObject FaultLine;
        internal static GameObject CrushSlam;
        internal static GameObject GolemShockwave;

        /// <summary>Abominable uses an icy blue funnel; the default is purple.</summary>
        internal static GameObject SiphonEffectFor(CharacterBody body)
        {
            if (body && body.skinIndex >= 1 && SiphonRaiseAbominable)
                return SiphonRaiseAbominable;
            return SiphonRaise;
        }
        internal static GameObject ApoptosisEruption;

        internal static void Init()
        {
            if (AxeImpact)
                return;
            AxeImpact = Load("RoR2/Base/Merc/OmniImpactVFXSlashMerc.prefab");
            AxeSwing = Load("RoR2/Base/Loader/LoaderSwingBasic.prefab");
            ShatterfallImpact = Load("RoR2/Base/Loader/LoaderGroundSlam.prefab");
            BlastExplosion = Load("RoR2/Base/Nullifier/NullifierExplosion.prefab");
            BlastTracer = Load("RoR2/DLC1/VoidSurvivor/VoidSurvivorBeamTracer.prefab");
            FootstepDust = Load("RoR2/Base/Common/VFX/CharacterLandImpact.prefab");
            MuzzleFlash = Load("RoR2/Base/Common/VFX/Muzzleflash1.prefab");
            SiphonRaise = Load("RoR2/Base/LunarGolem/LunarGolemShieldCharge.prefab");
            FaultLine = Load("RoR2/Base/ClayBruiser/ClayShockwaveEffect.prefab");
            CrushSlam = Load("RoR2/Base/Brother/BrotherSlamImpact.prefab");
            if (CrushSlam)
                CrushSlam = CreateScaledEffect(CrushSlam, "fxTerminusCrushSlam",
                    new Vector3(1f, 0.5f, 1f));
            GolemShockwave = Load("RoR2/Base/Golem/ExplosionGolem.prefab");
            if (SiphonRaise)
            {
                SiphonRaise = CreateTintedEffect(SiphonRaise, "fxTerminusSiphon",
                    new Color(0.62f, 0.25f, 1f));
                SiphonRaiseAbominable = CreateTintedEffect(SiphonRaise, "fxTerminusSiphonAbominable",
                    new Color(0.55f, 0.85f, 1f));
            }
            ApoptosisEruption = Load("RoR2/Base/Vagrant/VagrantNovaExplosion.prefab");
        }

        static GameObject Load(string path)
        {
            try
            {
                GameObject prefab = Addressables.LoadAssetAsync<GameObject>(path).WaitForCompletion();
                if (!prefab)
                    Log.Warning("Effect prefab not found: " + path);
                return prefab;
            }
            catch (System.Exception exception)
            {
                Log.Warning($"Could not load effect {path}: {exception.Message}");
                return null;
            }
        }

        internal static void Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            if (!prefab)
                return;
            EffectManager.SpawnEffect(prefab, new EffectData
            {
                origin = position,
                rotation = rotation,
                scale = scale
            }, true);
        }

        internal static void SpawnAtBody(GameObject prefab, CharacterBody body, float scale = 1f)
        {
            if (!body)
                return;
            Spawn(prefab, body.corePosition, body.gameObject.transform.rotation, scale);
        }

        internal static GameObject SpawnAt(GameObject prefab, Vector3 position, Quaternion rotation,
            Vector3 scale)
        {
            if (!prefab)
                return null;
            GameObject instance = Object.Instantiate(prefab, position, rotation);
            instance.transform.localScale = Vector3.Scale(instance.transform.localScale, scale);
            PrepareDirectInstance(instance);
            return instance;
        }

        // Directly instantiated effects never get EffectData, so components that
        // read it throw in Start.
        static void PrepareDirectInstance(GameObject instance)
        {
            ParticleSystemColorFromEffectData[] colorFromData =
                instance.GetComponentsInChildren<ParticleSystemColorFromEffectData>(true);
            for (int i = 0; i < colorFromData.Length; i++)
                Object.Destroy(colorFromData[i]);
        }

        internal static GameObject SpawnAttached(GameObject prefab, Transform parent,
            Vector3 localPosition, Quaternion localRotation, float scale = 1f)
        {
            if (!prefab || !parent)
                return null;
            GameObject instance = Object.Instantiate(prefab, parent);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            instance.transform.localScale *= scale;
            ScaleLocalParticleSystems(instance, scale);
            ScaleParticleValues(instance, scale);
            PrepareDirectInstance(instance);
            return instance;
        }

        // Belt and braces: also scale the authored particle values, and log what
        // the systems report so we can see which lever actually matters.
        static void ScaleParticleValues(GameObject instance, float scale)
        {
            ParticleSystem[] systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                float beforeSize = main.startSize.constant;
                main.startSize = ScaleCurve(main.startSize, scale);
                main.startSpeed = ScaleCurve(main.startSpeed, scale);
                ParticleSystem.ShapeModule shape = systems[i].shape;
                shape.radius *= scale;
                Log.Debug("Model", $"Siphon PS {i}: mode={main.scalingMode} localScale={systems[i].transform.localScale.y:0.###} " +
                    $"startSize {beforeSize:0.###} -> {main.startSize.constant:0.###} (x{scale:0.###})");
            }
        }

        static ParticleSystem.MinMaxCurve ScaleCurve(ParticleSystem.MinMaxCurve curve, float scale)
        {
            switch (curve.mode)
            {
                case ParticleSystemCurveMode.Constant:
                    return new ParticleSystem.MinMaxCurve(curve.constant * scale);
                case ParticleSystemCurveMode.TwoConstants:
                    return new ParticleSystem.MinMaxCurve(curve.constantMin * scale, curve.constantMax * scale);
                case ParticleSystemCurveMode.Curve:
                    return new ParticleSystem.MinMaxCurve(scale, curve.curve);
                case ParticleSystemCurveMode.TwoCurves:
                    return new ParticleSystem.MinMaxCurve(scale, curve.curveMin, curve.curveMax);
                default:
                    return curve;
            }
        }

        // scalingMode = Local means a particle system only reads its own
        // transform's scale, so the root scale alone does nothing.
        static void ScaleLocalParticleSystems(GameObject instance, float scale)
        {
            if (Mathf.Approximately(scale, 1f))
                return;
            ParticleSystem[] systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                if (main.scalingMode == ParticleSystemScalingMode.Local)
                    systems[i].transform.localScale *= scale;
            }
        }

        internal static void SpawnShake(Vector3 position, float amplitude, float duration, float radius)
        {
            ShakeEmitter emitter = ShakeEmitter.CreateSimpleShakeEmitter(position,
                new Wave { amplitude = amplitude, frequency = 20f, cycleOffset = 0f },
                duration, radius, true);
            if (emitter)
            {
                // No start delay: the shake must land with the footstep VFX.
                emitter.startDelay = 0f;
                emitter.shakeOnStart = true;
            }
        }

        // Clones a vanilla effect with a non-uniform scale (e.g. flatter slam VFX).
        static GameObject CreateScaledEffect(GameObject source, string name, Vector3 scale)
        {
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            EffectComponent effectComponent = clone.GetComponent<EffectComponent>();
            if (effectComponent)
                effectComponent.applyScale = true;
            clone.transform.localScale = Vector3.Scale(clone.transform.localScale, scale);
            Content.AddEffectDef(new EffectDef(clone));
            return clone;
        }

        // Clones a vanilla effect, tints it, and registers it as modded content.
        static GameObject CreateTintedEffect(GameObject source, string name, Color tint)
        {
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            EffectComponent effectComponent = clone.GetComponent<EffectComponent>();
            if (effectComponent)
                effectComponent.applyScale = true;
            ParticleSystem[] systems = clone.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                main.startColor = TintGradient(main.startColor, tint);
                ParticleSystem.ColorOverLifetimeModule colorOverLifetime = systems[i].colorOverLifetime;
                if (colorOverLifetime.enabled)
                    colorOverLifetime.color = TintGradient(colorOverLifetime.color, tint);
                ParticleSystem.ColorBySpeedModule colorBySpeed = systems[i].colorBySpeed;
                if (colorBySpeed.enabled)
                    colorBySpeed.color = TintGradient(colorBySpeed.color, tint);
            }
            Content.AddEffectDef(new EffectDef(clone));
            return clone;
        }

        static ParticleSystem.MinMaxGradient TintGradient(ParticleSystem.MinMaxGradient gradient, Color tint)
        {
            switch (gradient.mode)
            {
                case ParticleSystemGradientMode.Color:
                    gradient.color = MultiplyColor(gradient.color, tint);
                    return gradient;
                case ParticleSystemGradientMode.TwoColors:
                    gradient.colorMin = MultiplyColor(gradient.colorMin, tint);
                    gradient.colorMax = MultiplyColor(gradient.colorMax, tint);
                    return gradient;
                case ParticleSystemGradientMode.Gradient:
                    gradient.gradient = TintGradient(gradient.gradient, tint);
                    return gradient;
                case ParticleSystemGradientMode.TwoGradients:
                    gradient.gradientMin = TintGradient(gradient.gradientMin, tint);
                    gradient.gradientMax = TintGradient(gradient.gradientMax, tint);
                    return gradient;
                default:
                    return gradient;
            }
        }

        static Gradient TintGradient(Gradient gradient, Color tint)
        {
            if (gradient == null)
                return gradient;
            GradientColorKey[] colorKeys = gradient.colorKeys;
            for (int i = 0; i < colorKeys.Length; i++)
                colorKeys[i].color = MultiplyColor(colorKeys[i].color, tint);
            gradient.colorKeys = colorKeys;
            return gradient;
        }

        static Color MultiplyColor(Color color, Color tint)
        {
            return new Color(color.r * tint.r, color.g * tint.g, color.b * tint.b, color.a);
        }
    }
}
