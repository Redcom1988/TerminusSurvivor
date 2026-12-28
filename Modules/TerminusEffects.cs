using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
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
        internal static GameObject AxeImpactDefault;
        internal static GameObject AxeImpactAbominable;
        internal static GameObject AbyssalSlamDefault;
        internal static GameObject AbyssalSlamAbominable;
        internal static GameObject AbyssalRiftRocksDefault;
        internal static GameObject AbyssalRiftRocksAbominable;
        internal static Material AbyssalArmorOverlayDefault;
        internal static Material AbyssalArmorOverlayAbominable;
        internal static GameObject AbyssalDismissalExplosionDefault;
        internal static GameObject AbyssalDismissalExplosionAbominable;
        internal static GameObject AbyssalRiftNodeDefault;
        internal static GameObject AbyssalRiftNodeAbominable;
        internal static GameObject AbyssalRiftIndicatorDefault;
        internal static GameObject AbyssalRiftIndicatorAbominable;
        internal static GameObject AxeSwing;
        internal static GameObject AxeSwingDefault;
        internal static GameObject AxeSwingAbominable;
        internal static GameObject AxeSwingDefaultRage;
        internal static GameObject AxeSwingAbominableRage;
        internal static GameObject BlastTracerDefault;
        internal static GameObject BlastTracerAbominable;
        internal static GameObject BlastTracerDefaultRage;
        internal static GameObject BlastTracerAbominableRage;
        internal static GameObject ShatterfallImpact;
        internal static GameObject BlastExplosion;
        internal static GameObject BlastExplosionDefault;
        internal static GameObject BlastExplosionAbominable;
        internal static GameObject BlastExplosionDefaultRage;
        internal static GameObject BlastExplosionAbominableRage;
        internal static GameObject BlastTracer;
        internal static GameObject FootstepDust;
        internal static GameObject MuzzleFlash;
        internal static GameObject SiphonRaise;
        internal static GameObject SiphonRaiseAbominable;
        internal static GameObject RageAura;
        internal static GameObject AbyssalAuraDefault;
        internal static GameObject AbyssalAuraAbominable;
        internal static GameObject AbyssalRitualAoeDefault;
        internal static GameObject AbyssalRitualAoeAbominable;
        internal static GameObject AbyssalBurst;
        internal static GameObject FaultLine;
        internal static GameObject CrushSlam;
        internal static GameObject GolemShockwave;

        internal static int VariantIndex(CharacterBody body, bool rage)
        {
            int index = body && body.skinIndex >= 1 ? 1 : 0;
            if (rage)
                index += 2;
            return index;
        }

        internal static GameObject AxeSwingVariant(int variant)
        {
            switch (variant)
            {
                case 1: return AxeSwingAbominable ?? AxeSwing;
                case 2: return AxeSwingDefaultRage ?? AxeSwing;
                case 3: return AxeSwingAbominableRage ?? AxeSwing;
                default: return AxeSwingDefault ?? AxeSwing;
            }
        }

        internal static GameObject SiphonVariant(int variant)
        {
            return variant == 1 && SiphonRaiseAbominable
                ? SiphonRaiseAbominable : SiphonRaise;
        }

        /// <summary>Abominable uses an icy blue funnel; the default is purple.</summary>
        internal static GameObject SiphonEffectFor(CharacterBody body)
        {
            if (body && body.skinIndex >= 1 && SiphonRaiseAbominable)
                return SiphonRaiseAbominable;
            return SiphonRaise;
        }

        /// <summary>Axe slash colour: skin first, then Rage layered on top.</summary>
        internal static GameObject AxeSwingFor(CharacterBody body, bool rage)
        {
            bool abominable = body && body.skinIndex >= 1;
            if (rage)
                return (abominable ? AxeSwingAbominableRage : AxeSwingDefaultRage) ??
                       (abominable ? AxeSwingAbominable : AxeSwingDefault) ?? AxeSwing;
            return (abominable ? AxeSwingAbominable : AxeSwingDefault) ?? AxeSwing;
        }

        /// <summary>Reanimate eruption colour: skin first, then Rage layered on top.</summary>
        internal static GameObject ApoptosisEruptionFor(CharacterBody body, bool rage)
        {
            bool abominable = body && body.skinIndex >= 1;
            if (rage)
                return (abominable ? ApoptosisEruptionAbominableRage : ApoptosisEruptionDefaultRage) ??
                       (abominable ? ApoptosisEruptionAbominable : ApoptosisEruptionDefault) ??
                       ApoptosisEruption;
            return (abominable ? ApoptosisEruptionAbominable : ApoptosisEruptionDefault) ??
                   ApoptosisEruption;
        }

        /// <summary>Blast impact colour: skin first, then Rage layered on top.</summary>
        internal static GameObject BlastExplosionFor(CharacterBody body, bool rage)
        {
            bool abominable = body && body.skinIndex >= 1;
            if (rage)
                return (abominable ? BlastExplosionAbominableRage : BlastExplosionDefaultRage) ??
                       (abominable ? BlastExplosionAbominable : BlastExplosionDefault) ?? BlastExplosion;
            return (abominable ? BlastExplosionAbominable : BlastExplosionDefault) ?? BlastExplosion;
        }

        /// <summary>Blast tracer colour: skin first, then Rage layered on top.</summary>
        internal static GameObject BlastTracerFor(CharacterBody body, bool rage)
        {
            bool abominable = body && body.skinIndex >= 1;
            if (rage)
                return (abominable ? BlastTracerAbominableRage : BlastTracerDefaultRage) ??
                       (abominable ? BlastTracerAbominable : BlastTracerDefault) ?? BlastTracer;
            return (abominable ? BlastTracerAbominable : BlastTracerDefault) ?? BlastTracer;
        }
        internal static GameObject ApoptosisEruption;
        internal static GameObject ApoptosisEruptionDefault;
        internal static GameObject ApoptosisEruptionAbominable;
        internal static GameObject ApoptosisEruptionDefaultRage;
        internal static GameObject ApoptosisEruptionAbominableRage;

        internal static void Init()
        {
            if (AxeImpact)
                return;
            Color purple = new Color(0.62f, 0.25f, 1f);
            Color whiteLightBlue = new Color(0.82f, 0.93f, 1f);
            AxeImpact = Load("RoR2/Base/Merc/OmniImpactVFXSlashMerc.prefab");
            if (AxeImpact)
            {
                AxeImpactDefault = CreateTintedEffect(AxeImpact, "fxTerminusAxeImpactDefault", purple);
                AxeImpactAbominable = CreateTintedEffect(AxeImpact, "fxTerminusAxeImpactAbominable", whiteLightBlue);
            }
            AxeSwing = Load("RoR2/Base/Loader/LoaderSwingBasic.prefab");
            // Skin and Rage colour variants of one base effect (layered tint).
            Color purplishRed = new Color(0.9f, 0.15f, 0.45f);
            Color lightRed = new Color(1f, 0.45f, 0.45f);
            AxeSwingDefault = CreateTintedVisual(AxeSwing, "fxTerminusSwingDefault", purple);
            AxeSwingAbominable = CreateTintedVisual(AxeSwing, "fxTerminusSwingAbominable", whiteLightBlue);
            AxeSwingDefaultRage = CreateTintedVisual(AxeSwing, "fxTerminusSwingDefaultRage", purplishRed);
            AxeSwingAbominableRage = CreateTintedVisual(AxeSwing, "fxTerminusSwingAbominableRage", lightRed);
            ShatterfallImpact = Load("RoR2/Base/Loader/LoaderGroundSlam.prefab");
            BlastExplosion = Load("RoR2/Base/Nullifier/NullifierExplosion.prefab");
            if (BlastExplosion)
            {
                BlastExplosionDefault = ScaleEffect(CreateTintedEffect(BlastExplosion,
                    "fxTerminusBlastImpactDefault", purple, true), 3f);
                BlastExplosionAbominable = ScaleEffect(CreateTintedEffect(BlastExplosion,
                    "fxTerminusBlastImpactAbominable", whiteLightBlue, true), 3f);
                BlastExplosionDefaultRage = ScaleEffect(CreateTintedEffect(BlastExplosion,
                    "fxTerminusBlastImpactDefaultRage", purplishRed, true), 3f);
                BlastExplosionAbominableRage = ScaleEffect(CreateTintedEffect(BlastExplosion,
                    "fxTerminusBlastImpactAbominableRage", lightRed, true), 3f);
            }
            // Bandit pistol tracer: short streak, widened and lengthened 2x.
            BlastTracer = Load("RoR2/Base/Bandit2/TracerBanditPistol.prefab");
            BlastTracerDefault = CreateTintedVisual(BlastTracer, "fxTerminusTracerDefault", purple, true);
            ConfigureTracer(BlastTracerDefault);
            RegisterTracerEffect(BlastTracerDefault);
            BlastTracerAbominable = CreateTintedVisual(BlastTracer, "fxTerminusTracerAbominable", whiteLightBlue, true);
            ConfigureTracer(BlastTracerAbominable);
            RegisterTracerEffect(BlastTracerAbominable);
            BlastTracerDefaultRage = CreateTintedVisual(BlastTracer, "fxTerminusTracerDefaultRage", purplishRed, true);
            ConfigureTracer(BlastTracerDefaultRage);
            RegisterTracerEffect(BlastTracerDefaultRage);
            BlastTracerAbominableRage = CreateTintedVisual(BlastTracer, "fxTerminusTracerAbominableRage", lightRed, true);
            ConfigureTracer(BlastTracerAbominableRage);
            RegisterTracerEffect(BlastTracerAbominableRage);
            FootstepDust = Load("RoR2/Base/Common/VFX/CharacterLandImpact.prefab");
            MuzzleFlash = Load("RoR2/Base/Common/VFX/Muzzleflash1.prefab");
            SiphonRaise = Load("RoR2/Base/LunarGolem/LunarGolemShieldCharge.prefab");
            FaultLine = Load("RoR2/Base/Titan/TitanFistEffect.prefab");
            if (FaultLine)
            {
                FaultLine = CreateScaledEffect(FaultLine, "fxTerminusFaultLine",
                    new Vector3(0.6f, 0.6f, 0.6f), true);
                RemoveComponents<ShakeEmitter>(FaultLine);
                DestroyOnTimer faultLineTimer = FaultLine.GetComponent<DestroyOnTimer>();
                if (!faultLineTimer)
                    faultLineTimer = FaultLine.AddComponent<DestroyOnTimer>();
                faultLineTimer.duration = Mathf.Max(0.1f, TerminusTuning.FaultLineVfxLifetime);
            }
            CrushSlam = Load("RoR2/Base/Brother/BrotherSlamImpact.prefab");
            if (CrushSlam)
                CrushSlam = CreateScaledEffect(CrushSlam, "fxTerminusCrushSlam",
                    new Vector3(1f, 0.5f, 1f));
            // Crush follow-up waves: LoaderGroundSlam has a clear bright ring
            // and flash. Its EffectData.scale is the radius in meters, so keep
            // the raw prefab and pass each wave's real radius.
            GolemShockwave = Load("RoR2/Base/Loader/LoaderGroundSlam.prefab");
            if (SiphonRaise)
            {
                SiphonRaise = CreateTintedEffect(SiphonRaise, "fxTerminusSiphon",
                    new Color(0.62f, 0.25f, 1f));
                SiphonRaiseAbominable = CreateTintedEffect(SiphonRaise, "fxTerminusSiphonAbominable",
                    new Color(0.55f, 0.85f, 1f));
            }
            RageAura = Load("RoR2/Base/LunarGolem/LunarGolemShieldCharge.prefab");
            if (RageAura)
                RageAura = CreateTintedEffect(RageAura, "fxTerminusRage", new Color(1f, 0.15f, 0.1f));
            Color abyssalPurple = new Color(0.55f, 0.18f, 0.95f);
            GameObject voidRezSource = Load("RoR2/DLC1/ExtraLifeVoid/VoidRezEffect.prefab");
            if (voidRezSource)
            {
                AbyssalAuraDefault = CreateAbyssalAura(voidRezSource,
                    "fxTerminusAbyssalAuraDefault", abyssalPurple);
                AbyssalAuraAbominable = CreateAbyssalAura(voidRezSource,
                    "fxTerminusAbyssalAuraAbominable", whiteLightBlue);
            }
            // Rift Step dismantle/rebuild rocks.
            GameObject armorSource = Load("RoR2/Base/Titan/TitanRechargeRocksEffect.prefab");
            if (armorSource)
            {
                AbyssalRiftRocksDefault = CreateAbyssalArmorEffect(armorSource,
                    "fxTerminusAbyssalRiftRocksDefault", abyssalPurple);
                AbyssalRiftRocksAbominable = CreateAbyssalArmorEffect(armorSource,
                    "fxTerminusAbyssalRiftRocksAbominable", whiteLightBlue);
            }
            // Abyssal Armor overlay: void shield is purple, PSG shield is blue.
            AbyssalArmorOverlayDefault = LoadMaterial(
                "RoR2/DLC1/MissileVoid/matEnergyShieldVoid.mat");
            AbyssalArmorOverlayAbominable = LoadMaterial(
                "RoR2/Base/Common/matEnergyShield.mat");
            if (!AbyssalArmorOverlayDefault)
                AbyssalArmorOverlayDefault = AbyssalArmorOverlayAbominable;
            if (!AbyssalArmorOverlayAbominable)
                AbyssalArmorOverlayAbominable = AbyssalArmorOverlayDefault;
            GameObject dismissalSource = Load("RoR2/Base/ImpBoss/ImpBossGroundSlam.prefab");
            if (dismissalSource)
            {
                AbyssalDismissalExplosionDefault = CreateTintedEffect(dismissalSource,
                    "fxTerminusAbyssalDismissalDefault", abyssalPurple, true, true);
                AbyssalDismissalExplosionAbominable = CreateTintedEffect(dismissalSource,
                    "fxTerminusAbyssalDismissalAbominable", whiteLightBlue, true, true);
            }
            GameObject ritualSource = Load("RoR2/Base/Heretic/HereticSpawnEffect.prefab");
            if (!ritualSource)
                ritualSource = Load("RoR2/Base/Common/VoidDeathBombExplosion.prefab");
            if (ritualSource)
            {
                AbyssalRitualAoeDefault = CreateTintedEffect(ritualSource,
                    "fxTerminusAbyssalRitualAoeDefault", new Color(0.45f, 0.12f, 0.85f), true, true,
                    new[] { "PP" });
                AbyssalRitualAoeAbominable = CreateTintedEffect(ritualSource,
                    "fxTerminusAbyssalRitualAoeAbominable", whiteLightBlue, true, true,
                    new[] { "PP" });
            }
            GameObject riftNodeSource = Load("RoR2/Base/Common/VFX/ShrineUseEffect.prefab");
            if (riftNodeSource)
            {
                AbyssalRiftNodeDefault = CreateRiftNode(riftNodeSource,
                    "fxTerminusAbyssalRiftNodeDefault", abyssalPurple);
                AbyssalRiftNodeAbominable = CreateRiftNode(riftNodeSource,
                    "fxTerminusAbyssalRiftNodeAbominable", whiteLightBlue);
                AbyssalRiftIndicatorDefault = CreateRiftIndicator(riftNodeSource,
                    "fxTerminusAbyssalRiftIndicatorDefault", abyssalPurple);
                AbyssalRiftIndicatorAbominable = CreateRiftIndicator(riftNodeSource,
                    "fxTerminusAbyssalRiftIndicatorAbominable", whiteLightBlue);
            }
            GameObject abyssalSlamSource = Load("RoR2/Base/Loader/LoaderGroundSlam.prefab");
            if (abyssalSlamSource)
            {
                AbyssalSlamDefault = CreateTintedEffect(abyssalSlamSource,
                    "fxTerminusAbyssalSlamDefault", purple, true);
                AbyssalSlamAbominable = CreateTintedEffect(abyssalSlamSource,
                    "fxTerminusAbyssalSlamAbominable", whiteLightBlue, true);
            }
            AbyssalBurst = Load("RoR2/Base/ImpBoss/ImpVoidspikeExplosion.prefab");
            if (AbyssalBurst)
            {
                AbyssalBurst = CreateTintedEffect(AbyssalBurst, "fxTerminusAbyssalBurst",
                    abyssalPurple, true);
                AbyssalBurst = ScaleEffect(AbyssalBurst, 1.8f);
            }
            ApoptosisEruption = Load("RoR2/Base/Vagrant/VagrantNovaExplosion.prefab");
            if (ApoptosisEruption)
            {
                ApoptosisEruptionDefault = CreateTintedEffect(ApoptosisEruption,
                    "fxTerminusEruptionDefault", purple, true);
                ApoptosisEruptionAbominable = CreateTintedEffect(ApoptosisEruption,
                    "fxTerminusEruptionAbominable", whiteLightBlue, true);
                ApoptosisEruptionDefaultRage = CreateTintedEffect(ApoptosisEruption,
                    "fxTerminusEruptionDefaultRage", purplishRed, true);
                ApoptosisEruptionAbominableRage = CreateTintedEffect(ApoptosisEruption,
                    "fxTerminusEruptionAbominableRage", lightRed, true);
            }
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

        static Material LoadMaterial(string path)
        {
            try
            {
                Material material = Addressables.LoadAssetAsync<Material>(path).WaitForCompletion();
                if (!material)
                    Log.Warning("Shield material not found: " + path);
                return material;
            }
            catch (System.Exception exception)
            {
                Log.Warning($"Could not load shield material {path}: {exception.Message}");
                return null;
            }
        }

        internal static GameObject AbyssalRiftRocksFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalRiftRocksAbominable : AbyssalRiftRocksDefault) ??
                AbyssalRiftRocksDefault;
        }

        internal static Material AbyssalArmorOverlayFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalArmorOverlayAbominable : AbyssalArmorOverlayDefault) ??
                AbyssalArmorOverlayDefault;
        }

        internal static GameObject AbyssalAuraFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalAuraAbominable : AbyssalAuraDefault) ?? AbyssalAuraDefault;
        }

        internal static GameObject AbyssalDismissalExplosionFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalDismissalExplosionAbominable : AbyssalDismissalExplosionDefault) ?? AbyssalDismissalExplosionDefault;
        }

        static Transform FindChildRecursive(Transform root, string name)
        {
            if (!root || root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), name);
                if (found)
                    return found;
            }
            return null;
        }

        static void RemoveNamedChildren(GameObject root, params string[] names)
        {
            if (!root)
                return;
            for (int i = 0; i < names.Length; i++)
            {
                Transform found = FindChildRecursive(root.transform, names[i]);
                while (found)
                {
                    Object.DestroyImmediate(found.gameObject);
                    found = FindChildRecursive(root.transform, names[i]);
                }
            }
        }

        static void RemoveComponents<T>(GameObject root) where T : Component
        {
            if (!root)
                return;
            T[] components = root.GetComponentsInChildren<T>(true);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i])
                    Object.DestroyImmediate(components[i]);
            }
        }

        static void ClearEffectSound(GameObject root)
        {
            EffectComponent effect = root ? root.GetComponent<EffectComponent>() : null;
            if (effect)
                effect.soundName = string.Empty;
        }

        static GameObject CreateAbyssalAura(GameObject source, string name, Color tint)
        {
            if (!source)
                return null;
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            RemoveNamedChildren(clone, "Sphere", "TextCamScaler", "WingEffect", "Goo, Medium");
            RemoveComponents<ShakeEmitter>(clone);
            TintParticles(clone, tint, true);
            AddRuntimeTint(clone, tint, true);
            return clone;
        }

        static GameObject CreateAbyssalArmorEffect(GameObject source, string name, Color tint)
        {
            if (!source)
                return null;
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            RemoveComponents<ShakeEmitter>(clone);
            RemoveComponents<ScaleParticleSystemDuration>(clone);
            RemoveComponents<DetachParticleOnDestroyAndEndEmission>(clone);
            RemoveNamedChildren(clone, "Point light", "Distortion", "Sparks,Wiggly");
            TintParticles(clone, tint, true);
            AddRuntimeTint(clone, tint, true);
            ForceChildTint(clone, "3DDebris", tint);
            ForceChildTint(clone, "Sparks, Trail", tint);
            return clone;
        }

        static void ForceChildTint(GameObject root, string childName, Color tint)
        {
            Transform child = FindChildRecursive(root ? root.transform : null, childName);
            if (!child)
                return;
            ParticleSystem[] systems = child.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                float alpha = main.startColor.mode == ParticleSystemGradientMode.Color
                    ? main.startColor.color.a : 1f;
                main.startColor = new ParticleSystem.MinMaxGradient(TintKeepingAlpha(tint, alpha));
                ParticleSystem.ColorOverLifetimeModule lifetime = systems[i].colorOverLifetime;
                if (lifetime.enabled)
                {
                    Gradient gradient = lifetime.color.gradient;
                    if (gradient != null)
                        lifetime.color = RecoloredGradient(gradient, tint);
                }
                ParticleSystem.ColorBySpeedModule bySpeed = systems[i].colorBySpeed;
                if (bySpeed.enabled)
                {
                    Gradient gradient = bySpeed.color.gradient;
                    if (gradient != null)
                        bySpeed.color = RecoloredGradient(gradient, tint);
                }
            }
            Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                for (int j = 0; j < materials.Length; j++)
                {
                    if (!materials[j])
                        continue;
                    Material material = new Material(materials[j]);
                    ApplyTintToMaterial(material, tint, true);
                    materials[j] = material;
                }
                renderers[i].sharedMaterials = materials;
            }
            TrailRenderer[] trails = child.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
            {
                trails[i].colorGradient = RecoloredGradient(trails[i].colorGradient, tint);
                trails[i].startColor = TintKeepingAlpha(tint, trails[i].startColor.a);
                trails[i].endColor = TintKeepingAlpha(tint, trails[i].endColor.a);
            }
            LineRenderer[] lines = child.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
                SetLineColors(lines[i], tint);
        }

        internal static GameObject AxeImpactFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AxeImpactAbominable : AxeImpactDefault) ?? AxeImpact;
        }

        internal static GameObject AbyssalSlamFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalSlamAbominable : AbyssalSlamDefault) ?? ShatterfallImpact;
        }

        internal static GameObject AbyssalRiftNodeFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalRiftNodeAbominable : AbyssalRiftNodeDefault) ?? AbyssalRiftNodeDefault;
        }

        internal static GameObject AbyssalRiftIndicatorFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalRiftIndicatorAbominable : AbyssalRiftIndicatorDefault) ??
                AbyssalRiftIndicatorDefault;
        }

        static GameObject CreateRiftIndicator(GameObject source, string name, Color tint)
        {
            if (!source)
                return null;
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            clone.transform.localScale = Vector3.one;
            RemoveComponents<ShakeEmitter>(clone);
            ClearEffectSound(clone);
            ParticleSystem[] systems = clone.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                main.loop = true;
            }
            TintParticles(clone, tint, true);
            AddRuntimeTint(clone, tint, true);
            return clone;
        }

        static GameObject CreateRiftNode(GameObject source, string name, Color tint)
        {
            if (!source)
                return null;
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            RemoveComponents<ShakeEmitter>(clone);
            EffectComponent effect = clone.GetComponent<EffectComponent>();
            if (!effect)
                effect = clone.AddComponent<EffectComponent>();
            effect.applyScale = true;
            effect.soundName = string.Empty;
            DestroyOnTimer timer = clone.GetComponent<DestroyOnTimer>();
            if (!timer)
                timer = clone.AddComponent<DestroyOnTimer>();
            timer.duration = 1.5f;
            TintParticles(clone, tint, true);
            AddRuntimeTint(clone, tint, true);
            Content.AddEffectDef(new EffectDef(clone));
            return clone;
        }

        internal static GameObject AbyssalRitualAoeFor(CharacterBody body)
        {
            bool abominable = body && body.skinIndex >= 1;
            return (abominable ? AbyssalRitualAoeAbominable : AbyssalRitualAoeDefault) ?? AbyssalRitualAoeDefault;
        }

        internal static void Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            if (!prefab)
                return;
            SpawnNetworked(prefab, new EffectData
            {
                origin = position,
                rotation = rotation,
                scale = scale
            });
        }

        /// <summary>
        /// One-shot effect visible on the host and every client exactly once.
        /// EffectManager.SpawnEffect(transmit: true) does not spawn locally when
        /// NetworkServer.active, so the server also plays a local copy.
        /// </summary>
        internal static void SpawnNetworked(GameObject prefab, EffectData data)
        {
            if (!prefab || data == null)
                return;
            if (NetworkServer.active)
            {
                // Sends to remote clients, then plays only on the host.
                EffectManager.SpawnEffect(prefab, data, true);
                EffectManager.SpawnEffect(prefab, data, false);
            }
            else
            {
                // Plays locally, then relays through the server to other clients.
                EffectManager.SpawnEffect(prefab, data, true);
            }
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

        internal static GameObject SpawnFollowing(GameObject prefab, Transform parent,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject instance = SpawnAt(prefab, position, rotation, scale);
            if (instance && parent)
                instance.transform.SetParent(parent, true);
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
            PrepareDirectInstance(instance);
            return instance;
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
                new Wave { amplitude = amplitude * 0.4f, frequency = 20f, cycleOffset = 0f },
                duration, radius, true);
            if (emitter)
            {
                // No start delay: the shake must land with the footstep VFX.
                emitter.startDelay = 0f;
                emitter.shakeOnStart = true;
            }
        }

        static void ConfigureTracer(GameObject prefab)
        {
            if (!prefab)
                return;
            Tracer tracer = prefab.GetComponent<Tracer>();
            if (tracer)
            {
                tracer.speed = TerminusTuning.BlastTracerSpeed * 0.8f;
                tracer.length = 9f;
            }
            LineRenderer[] lines = prefab.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].startWidth = 2.4f;
                lines[i].endWidth = 2.4f;
            }
            Components.TerminusTracerScale scale =
                prefab.GetComponent<Components.TerminusTracerScale>();
            if (!scale)
                scale = prefab.AddComponent<Components.TerminusTracerScale>();
            scale.baseWidth = 2.4f;
            scale.baseLength = 9f;
        }

        static GameObject ScaleEffect(GameObject effect, float scale)
        {
            if (effect)
                effect.transform.localScale *= scale;
            return effect;
        }

        // Tracers pool themselves on arrival, so the EffectDef must allow pooling.
        static void RegisterTracerEffect(GameObject prefab)
        {
            if (!prefab)
                return;
            EffectDef effectDef = new EffectDef(prefab);
            effectDef.shouldPool = true;
            Content.AddEffectDef(effectDef);
        }

        // Clones a vanilla effect with a non-uniform scale (e.g. flatter slam VFX).
        static GameObject CreateScaledEffect(GameObject source, string name, Vector3 scale,
            bool silent = false)
        {
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            EffectComponent effectComponent = clone.GetComponent<EffectComponent>();
            if (!effectComponent)
                effectComponent = clone.AddComponent<EffectComponent>();
            effectComponent.applyScale = true;
            if (silent)
                effectComponent.soundName = string.Empty;
            clone.transform.localScale = Vector3.Scale(clone.transform.localScale, scale);
            Content.AddEffectDef(new EffectDef(clone));
            return clone;
        }

        // Clones a vanilla effect, tints it, and registers it as modded content.
        static GameObject CreateTintedEffect(GameObject source, string name, Color tint,
            bool replaceCloudRemap = false, bool silent = false, string[] removeChildren = null)
        {
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            EffectComponent effectComponent = clone.GetComponent<EffectComponent>();
            if (!effectComponent)
                effectComponent = clone.AddComponent<EffectComponent>();
            effectComponent.applyScale = true;
            if (silent)
                effectComponent.soundName = string.Empty;
            if (removeChildren != null && removeChildren.Length > 0)
                RemoveNamedChildren(clone, removeChildren);
            TintParticles(clone, tint, replaceCloudRemap);
            AddRuntimeTint(clone, tint, replaceCloudRemap);
            Content.AddEffectDef(new EffectDef(clone));
            return clone;
        }

        // Tinted clone for direct instantiation (no EffectDef registration).
        static GameObject CreateTintedVisual(GameObject source, string name, Color tint,
            bool replaceCloudRemap = false)
        {
            if (!source)
                return null;
            GameObject clone = PrefabAPI.InstantiateClone(source, name, false);
            TintParticles(clone, tint, replaceCloudRemap);
            AddRuntimeTint(clone, tint, replaceCloudRemap);
            return clone;
        }

        static void AddRuntimeTint(GameObject clone, Color tint, bool replaceCloudRemap)
        {
            Components.TerminusTintOnEnable runtimeTint =
                clone.GetComponent<Components.TerminusTintOnEnable>();
            if (!runtimeTint)
                runtimeTint = clone.AddComponent<Components.TerminusTintOnEnable>();
            runtimeTint.tint = tint;
            runtimeTint.replaceCloudRemap = replaceCloudRemap;
        }

        internal static void ApplyTintToInstance(GameObject root, Color tint,
            bool replaceCloudRemap)
        {
            if (!root)
                return;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                for (int j = 0; j < materials.Length; j++)
                {
                    if (materials[j])
                        ApplyTintToMaterial(materials[j], tint, replaceCloudRemap);
                }
            }
            LineRenderer[] lines = root.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                SetLineColors(lines[i], tint);
            }
            TrailRenderer[] trails = root.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
            {
                trails[i].colorGradient = RecoloredGradient(trails[i].colorGradient, tint);
                Color start = TintKeepingAlpha(tint, trails[i].startColor.a);
                Color end = TintKeepingAlpha(tint, trails[i].endColor.a);
                trails[i].startColor = start;
                trails[i].endColor = end;
            }
        }

        static void TintParticles(GameObject clone, Color tint, bool replaceCloudRemap)
        {
            ParticleSystem[] systems = clone.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem.MainModule main = systems[i].main;
                // Solid colours are replaced so white can actually be white;
                // keep the original alpha so fades stay fades.
                ParticleSystem.MinMaxGradient start = main.startColor;
                if (start.mode == ParticleSystemGradientMode.Color)
                {
                    Color color = TintKeepingAlpha(tint, start.color.a);
                    main.startColor = new ParticleSystem.MinMaxGradient(color);
                }
                else
                {
                    main.startColor = TintGradient(start, tint);
                }
                ParticleSystem.ColorOverLifetimeModule colorOverLifetime = systems[i].colorOverLifetime;
                if (colorOverLifetime.enabled)
                    colorOverLifetime.color = TintGradient(colorOverLifetime.color, tint);
                ParticleSystem.ColorBySpeedModule colorBySpeed = systems[i].colorBySpeed;
                if (colorBySpeed.enabled)
                    colorBySpeed.color = TintGradient(colorBySpeed.color, tint);
            }

            // Tint every renderer material, including mesh pieces and particle
            // materials that carry their own base colour.
            Renderer[] renderers = clone.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] materials = renderers[i].sharedMaterials;
                for (int j = 0; j < materials.Length; j++)
                {
                    if (materials[j])
                        materials[j] = TintedMaterial(materials[j], tint, replaceCloudRemap);
                }
                renderers[i].sharedMaterials = materials;
            }

            // Tracers are lines and trails, not particles. Their vertex gradient
            // has a hard-coded end colour, so replace its hue with the tint.
            LineRenderer[] lines = clone.GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                SetLineColors(lines[i], tint);
            }
            TrailRenderer[] trails = clone.GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < trails.Length; i++)
            {
                trails[i].colorGradient = RecoloredGradient(trails[i].colorGradient, tint);
                Color start = TintKeepingAlpha(tint, trails[i].startColor.a);
                Color end = TintKeepingAlpha(tint, trails[i].endColor.a);
                trails[i].startColor = start;
                trails[i].endColor = end;
            }
        }

        static void SetLineColors(LineRenderer line, Color tint)
        {
            line.colorGradient = RecoloredGradient(line.colorGradient, tint);
            Color start = TintKeepingAlpha(tint, line.startColor.a);
            Color end = TintKeepingAlpha(tint, line.endColor.a);
            line.startColor = start;
            line.endColor = end;
        }

        static Color TintKeepingAlpha(Color tint, float alpha)
        {
            tint.a *= alpha;
            return tint;
        }

        static Gradient RecoloredGradient(Gradient source, Color tint)
        {
            Gradient gradient = new Gradient();
            GradientAlphaKey[] alphaKeys = source != null && source.alphaKeys.Length > 0
                ? source.alphaKeys
                : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
            GradientColorKey[] sourceKeys = source != null && source.colorKeys.Length > 0
                ? source.colorKeys
                : new[] { new GradientColorKey(tint, 0f), new GradientColorKey(tint, 1f) };
            GradientColorKey[] colorKeys = new GradientColorKey[sourceKeys.Length];
            for (int i = 0; i < sourceKeys.Length; i++)
                colorKeys[i] = new GradientColorKey(tint, sourceKeys[i].time);
            gradient.SetKeys(colorKeys, alphaKeys);
            return gradient;
        }

        static Material TintedMaterial(Material source, Color tint, bool replaceCloudRemap)
        {
            Material material = new Material(source);
            ApplyTintToMaterial(material, tint, replaceCloudRemap);
            return material;
        }

        static void ApplyTintToMaterial(Material material, Color tint, bool replaceCloudRemap)
        {
            // Cloud Remap shaders ignore runtime colour changes. Only the tracer
            // and blast impact opt into a plain unlit shader; axe swings keep
            // their original shader so alpha/additive fade stays intact.
            if (replaceCloudRemap && material.shader &&
                material.shader.name.Contains("Cloud Remap"))
            {
                Shader simple = Shader.Find("Sprites/Default") ??
                    Shader.Find("Legacy Shaders/Particles/Additive");
                if (simple)
                {
                    Texture mainTexture = material.mainTexture;
                    material.shader = simple;
                    if (mainTexture)
                        material.mainTexture = mainTexture;
                    material.SetColor("_Color", tint);
                    return;
                }
            }
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", TintKeepingAlpha(tint, material.GetColor("_Color").a));
            if (material.HasProperty("_TintColor"))
                material.SetColor("_TintColor", TintKeepingAlpha(tint, material.GetColor("_TintColor").a));
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", TintKeepingAlpha(tint, material.GetColor("_BaseColor").a));
            if (material.HasProperty("_EmissionColor"))
                material.SetColor("_EmissionColor", tint);
            if (material.HasProperty("_DisableRemapOn"))
                material.SetFloat("_DisableRemapOn", 1f);
            if (material.HasProperty("_VertexColorOn"))
                material.SetFloat("_VertexColorOn", 1f);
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
