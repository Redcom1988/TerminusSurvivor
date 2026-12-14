using R2API;
using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace TerminusSurvivor.Modules
{
    internal static class Projectiles
    {
        internal static GameObject BlastOrbPrefab;
        internal static GameObject DecimationOrbPrefab;

        internal static void Init()
        {
            if (BlastOrbPrefab)
                return;

            GameObject source = Addressables.LoadAssetAsync<GameObject>(
                "RoR2/Base/Commando/CommandoGrenadeProjectile.prefab").WaitForCompletion();
            if (!source)
            {
                Log.Error("Could not load the Commando grenade projectile.");
                return;
            }

            BlastOrbPrefab = CreateOrb(source, "TerminusCalamityBlastOrb", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, false);
            DecimationOrbPrefab = CreateOrb(source, "TerminusDecimationOrb", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationOrbProcCoefficient, true);
            Log.Message("Created the Terminus Calamity Blast projectiles.");
        }

        static GameObject CreateOrb(GameObject source, string name, float radius, float procCoefficient, bool homing)
        {
            GameObject orb = PrefabAPI.InstantiateClone(source, name, true);

            ProjectileController controller = orb.GetComponent<ProjectileController>();
            if (controller)
            {
                controller.procCoefficient = procCoefficient;
                controller.startSound = string.Empty;

                // Purple void orb look, 25% smaller than the vanilla ghost.
                GameObject voidGhost = Addressables.LoadAssetAsync<GameObject>(
                    "RoR2/Base/Nullifier/NullifierPreBombGhost.prefab").WaitForCompletion();
                if (voidGhost)
                {
                    GameObject scaledGhost = PrefabAPI.InstantiateClone(voidGhost,
                        voidGhost.name + "TerminusOrb", false);
                    scaledGhost.transform.localScale *= 0.75f;
                    controller.ghostPrefabAddress = new AssetReferenceT<GameObject>("");
#pragma warning disable CS0618 // Runtime-created ghosts cannot use an addressable asset reference.
                    controller.ghostPrefab = scaledGhost;
#pragma warning restore CS0618
                }
            }

            ProjectileDamage damage = orb.GetComponent<ProjectileDamage>();
            if (damage)
                damage.damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Secondary);

            ProjectileSimple simple = orb.GetComponent<ProjectileSimple>();
            if (simple)
            {
                simple.desiredForwardSpeed = 90f;
                simple.lifetime = 12f;
                simple.updateAfterFiring = false;
            }

            Rigidbody rigidbody = orb.GetComponent<Rigidbody>();
            if (rigidbody)
                rigidbody.useGravity = false;

            ProjectileImpactExplosion explosion = orb.GetComponent<ProjectileImpactExplosion>();
            if (explosion)
            {
                explosion.blastDamageCoefficient = 1f;
                explosion.blastProcCoefficient = procCoefficient;
                explosion.blastRadius = radius;
                explosion.falloffModel = BlastAttack.FalloffModel.None;
                explosion.destroyOnEnemy = true;
                explosion.destroyOnWorld = true;
                explosion.impactOnWorld = true;
                explosion.lifetime = 12f;
                explosion.lifetimeAfterImpact = 0f;
                explosion.childrenCount = 0;
                explosion.fireChildren = false;
                explosion.applyDot = false;
                explosion.impactEffect = null;
                explosion.explosionEffect = TerminusEffects.BlastExplosion;
            }

            if (!orb.GetComponent<TerminusBlastOrb>())
                orb.AddComponent<TerminusBlastOrb>();
            if (homing && !orb.GetComponent<TerminusHomingProjectile>())
                orb.AddComponent<TerminusHomingProjectile>();

            Content.AddProjectilePrefab(orb);
            return orb;
        }
    }
}
