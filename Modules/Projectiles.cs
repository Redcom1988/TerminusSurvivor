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
        internal static GameObject BlastOrbAbominablePrefab;
        internal static GameObject DecimationOrbAbominablePrefab;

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

            BlastOrbPrefab = CreateOrb(source, "TerminusCalamityBlastOrb", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, 15f, null);
            DecimationOrbPrefab = CreateOrb(source, "TerminusDecimationOrb", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationTracerProcCoefficient, 45f, null);
            // Abominable skin: white "snowball" orbs.
            Color abominableTint = new Color(0.9f, 0.95f, 1f);
            BlastOrbAbominablePrefab = CreateOrb(source, "TerminusCalamityBlastOrbAbominable", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, 15f, abominableTint);
            DecimationOrbAbominablePrefab = CreateOrb(source, "TerminusDecimationOrbAbominable", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationTracerProcCoefficient, 45f, abominableTint);
            Log.Message("Created the Terminus Calamity Blast projectiles.");
        }

        static GameObject CreateOrb(GameObject source, string name, float radius, float procCoefficient, float homingTurnRate, Color? ghostTint)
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
                    if (ghostTint.HasValue)
                    {
                        Renderer[] ghostRenderers = scaledGhost.GetComponentsInChildren<Renderer>(true);
                        for (int i = 0; i < ghostRenderers.Length; i++)
                        {
                            Material material = new Material(ghostRenderers[i].sharedMaterial);
                            if (material.HasProperty("_Color"))
                                material.SetColor("_Color", ghostTint.Value);
                            if (material.HasProperty("_EmColor"))
                                material.SetColor("_EmColor", ghostTint.Value);
                            ghostRenderers[i].sharedMaterial = material;
                        }
                    }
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
                simple.desiredForwardSpeed = TerminusTuning.BlastSpeed;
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
            if (homingTurnRate > 0f && !orb.GetComponent<TerminusHomingProjectile>())
            {
                TerminusHomingProjectile homing = orb.AddComponent<TerminusHomingProjectile>();
                homing.turnRate = homingTurnRate;
                homing.searchRadius = 14f;
                homing.homingDuration = 1.5f;
            }

            // Very slight hitbox forgiveness.
            SphereCollider sphere = orb.GetComponentInChildren<SphereCollider>();
            if (sphere)
                sphere.radius *= 1.3f;

            Content.AddProjectilePrefab(orb);
            return orb;
        }
    }
}
