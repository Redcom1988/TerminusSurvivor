using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;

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
        internal static GameObject SiphonRaise;
        internal static GameObject NecrosisEruption;

        internal static void Init()
        {
            if (AxeImpact)
                return;
            AxeImpact = Load("RoR2/Base/Merc/OmniImpactVFXSlashMerc.prefab");
            AxeSwing = Load("RoR2/Base/Loader/LoaderSwingBasic.prefab");
            ShatterfallImpact = Load("RoR2/Base/Loader/LoaderGroundSlam.prefab");
            BlastExplosion = Load("RoR2/Base/Nullifier/NullifierExplosion.prefab");
            SiphonRaise = Load("RoR2/Base/LunarGolem/LunarGolemShieldCharge.prefab");
            NecrosisEruption = Load("RoR2/Base/Vagrant/VagrantNovaExplosion.prefab");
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

        internal static void SpawnShake(Vector3 position, float amplitude, float duration, float radius)
        {
            ShakeEmitter.CreateSimpleShakeEmitter(position,
                new Wave { amplitude = amplitude, frequency = 20f, cycleOffset = 0f },
                duration, radius, true);
        }
    }
}
