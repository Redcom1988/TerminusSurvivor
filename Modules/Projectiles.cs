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

            // Decimation follows Artificer's Plasma Bolt handling: a networked
            // MageLightningbolt projectile with ProjectileImpactExplosion, so
            // it explodes on terrain and enemies with a real blast radius.
            GameObject mageSource = Addressables.LoadAssetAsync<GameObject>(
                "RoR2/Base/Mage/MageLightningboltBasic.prefab").WaitForCompletion();
            if (!mageSource)
            {
                Log.Warning("MageLightningboltBasic not found; using the grenade projectile for Decimation.");
                mageSource = source;
            }

            BlastOrbPrefab = CreateOrb(source, "TerminusCalamityBlastOrb", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, 15f, null, false);
            DecimationOrbPrefab = CreateOrb(mageSource, "TerminusDecimationOrb", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationTracerProcCoefficient, 30f, null, true);
            // Abominable skin: white "snowball" orbs.
            Color abominableTint = new Color(0.9f, 0.95f, 1f);
            BlastOrbAbominablePrefab = CreateOrb(source, "TerminusCalamityBlastOrbAbominable", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, 15f, abominableTint, false);
            DecimationOrbAbominablePrefab = CreateOrb(mageSource, "TerminusDecimationOrbAbominable", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationTracerProcCoefficient, 30f, abominableTint, true);
            Log.Message("Created the Terminus Calamity Blast projectiles.");
        }

        internal static GameObject DecimationOrbFor(CharacterBody body)
        {
            return body && body.skinIndex >= 1 && DecimationOrbAbominablePrefab
                ? DecimationOrbAbominablePrefab : DecimationOrbPrefab;
        }

        static GameObject CreateOrb(GameObject source, string name, float radius, float procCoefficient, float homingTurnRate, Color? ghostTint, bool decimation)
        {
            GameObject orb = PrefabAPI.InstantiateClone(source, name, true);

            ProjectileController controller = orb.GetComponent<ProjectileController>();
            if (controller)
            {
                controller.procCoefficient = procCoefficient;
                controller.startSound = string.Empty;

                // Purple void orb look, 25% smaller than the vanilla ghost.
                GameObject voidGhost = Addressables.LoadAssetAsync<GameObject>(
                    decimation ? "RoR2/Base/Mage/MageLightningboltGhost.prefab"
                               : "RoR2/Base/Nullifier/NullifierPreBombGhost.prefab").WaitForCompletion();
                if (voidGhost)
                {
                    GameObject scaledGhost = PrefabAPI.InstantiateClone(voidGhost,
                        voidGhost.name + "TerminusOrb", false);
                    scaledGhost.transform.localScale *= 0.75f;
                    if (decimation)
                    {
                        // Keep the projectile visual alive for the full flight
                        // lifetime instead of stopping at the stock 1s particle
                        // duration and leaving an invisible projectile.
                        ParticleSystem[] ghostParticles =
                            scaledGhost.GetComponentsInChildren<ParticleSystem>(true);
                        for (int i = 0; i < ghostParticles.Length; i++)
                        {
                            ParticleSystem.MainModule main = ghostParticles[i].main;
                            main.duration = TerminusTuning.DecimationProjectileLifetime;
                        }
                    }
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
            {
                DamageTypeCombo combo = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Secondary);
                if (decimation)
                {
                    combo.AddModdedDamageType(TerminusDamageTypes.BlastHit);
                    combo.AddModdedDamageType(TerminusDamageTypes.DecimationBlight);
                }
                damage.damageType = combo;
            }

            ProjectileSimple simple = orb.GetComponent<ProjectileSimple>();
            if (simple)
            {
                simple.desiredForwardSpeed = decimation
                    ? TerminusTuning.DecimationProjectileSpeed : TerminusTuning.BlastSpeed;
                simple.lifetime = decimation
                    ? TerminusTuning.DecimationProjectileLifetime + 0.25f : 12f;
                simple.updateAfterFiring = false;
                simple.enableVelocityOverLifetime = false;
                simple.oscillate = false;
            }

            Rigidbody rigidbody = orb.GetComponent<Rigidbody>();
            if (rigidbody)
            {
                rigidbody.useGravity = false;
                rigidbody.drag = 0f;
            }

            ProjectileImpactExplosion explosion = orb.GetComponent<ProjectileImpactExplosion>();
            if (explosion)
            {
                explosion.blastDamageCoefficient = 1f;
                // ProjectileController.procCoefficient already holds the
                // projectile proc; this field multiplies it, so keep it at 1.
                explosion.blastProcCoefficient = 1f;
                explosion.blastRadius = radius;
                explosion.blastAttackerFiltering = AttackerFiltering.NeverHitSelf;
                explosion.falloffModel = BlastAttack.FalloffModel.None;
                explosion.destroyOnEnemy = true;
                explosion.destroyOnWorld = true;
                explosion.impactOnWorld = true;
                explosion.lifetime = decimation
                    ? TerminusTuning.DecimationProjectileLifetime : 12f;
                explosion.lifetimeAfterImpact = 0f;
                explosion.childrenCount = 0;
                explosion.fireChildren = false;
                explosion.applyDot = false;
                explosion.impactEffect = null;
                explosion.explosionEffect = TerminusEffects.BlastExplosion;
                if (decimation)
                {
                    // Fallback skin colour even before the owner body is known.
                    GameObject skinExplosion = ghostTint.HasValue
                        ? TerminusEffects.BlastExplosionAbominable
                        : TerminusEffects.BlastExplosionDefault;
                    if (skinExplosion)
                        explosion.explosionEffect = skinExplosion;
                }
            }

            if (decimation)
            {
                if (!orb.GetComponent<TerminusDecimationProjectile>())
                    orb.AddComponent<TerminusDecimationProjectile>();
            }
            else if (!orb.GetComponent<TerminusBlastOrb>())
            {
                orb.AddComponent<TerminusBlastOrb>();
            }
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
