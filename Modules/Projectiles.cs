using R2API;
using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace TerminusSurvivor.Modules
{
    internal enum OrbKind
    {
        Blast,
        Decimation,
        Supernova
    }

    internal static class Projectiles
    {
        internal static GameObject BlastOrbPrefab;
        internal static GameObject DecimationOrbPrefab;
        internal static GameObject SupernovaOrbPrefab;
        internal static GameObject BlastOrbAbominablePrefab;
        internal static GameObject DecimationOrbAbominablePrefab;
        internal static GameObject SupernovaOrbAbominablePrefab;
        internal static GameObject AbyssalBeamPrefab;

        // ProjectileController.comboNumber carries the shot flags to the
        // server-spawned projectile: low bits are colour flags, the next five
        // bits are the Supernova charge count, and the top bit is Decimation.
        internal const int ComboAbominableBit = 1 << 0;
        internal const int ComboRageBit = 1 << 1;
        internal const int ComboChargeShift = 2;
        internal const int ComboChargeMask = 0x1F;
        internal const int ComboDecimationBit = 1 << 7;

        internal static byte PackCombo(CharacterBody body, bool raging, int charges, bool decimation)
        {
            int flags = body && body.skinIndex >= 1 ? ComboAbominableBit : 0;
            if (raging)
                flags |= ComboRageBit;
            flags |= Mathf.Clamp(charges, 0, ComboChargeMask) << ComboChargeShift;
            if (decimation)
                flags |= ComboDecimationBit;
            return (byte)flags;
        }

        internal static bool ComboHasAbominable(int combo) => (combo & ComboAbominableBit) != 0;
        internal static bool ComboHasRage(int combo) => (combo & ComboRageBit) != 0;
        internal static int ComboCharges(int combo) => (combo >> ComboChargeShift) & ComboChargeMask;
        internal static bool ComboHasDecimation(int combo) => (combo & ComboDecimationBit) != 0;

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

            // Decimation and Supernova follow Artificer's Plasma Bolt handling:
            // a networked MageLightningbolt projectile with
            // ProjectileImpactExplosion, so it explodes on terrain and enemies
            // with a real blast radius.
            GameObject mageSource = Addressables.LoadAssetAsync<GameObject>(
                "RoR2/Base/Mage/MageLightningboltBasic.prefab").WaitForCompletion();
            if (!mageSource)
            {
                Log.Warning("MageLightningboltBasic not found; using the grenade projectile for Decimation and Supernova.");
                mageSource = source;
            }

            BlastOrbPrefab = CreateOrb(source, "TerminusCalamityBlastOrb", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, 15f, null, OrbKind.Blast);
            DecimationOrbPrefab = CreateOrb(mageSource, "TerminusDecimationOrb", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationTracerProcCoefficient, 30f, null, OrbKind.Decimation);
            SupernovaOrbPrefab = CreateOrb(mageSource, "TerminusSupernovaOrb", TerminusTuning.SupernovaBaseRadius, TerminusTuning.SupernovaProcCoefficient, TerminusTuning.SupernovaHomingTurnRate, null, OrbKind.Supernova);
            // Abominable skin: white "snowball" orbs.
            Color abominableTint = new Color(0.9f, 0.95f, 1f);
            BlastOrbAbominablePrefab = CreateOrb(source, "TerminusCalamityBlastOrbAbominable", TerminusTuning.BlastRadius, TerminusTuning.BlastProcCoefficient, 15f, abominableTint, OrbKind.Blast);
            DecimationOrbAbominablePrefab = CreateOrb(mageSource, "TerminusDecimationOrbAbominable", TerminusTuning.DecimationBlastRadius, TerminusTuning.DecimationTracerProcCoefficient, 30f, abominableTint, OrbKind.Decimation);
            SupernovaOrbAbominablePrefab = CreateOrb(mageSource, "TerminusSupernovaOrbAbominable", TerminusTuning.SupernovaBaseRadius, TerminusTuning.SupernovaProcCoefficient, TerminusTuning.SupernovaHomingTurnRate, abominableTint, OrbKind.Supernova);
            GameObject swordBeam = LegacyResourcesAPI.Load<GameObject>("Prefabs/Projectiles/FMJ");
            if (swordBeam)
            {
                AbyssalBeamPrefab = PrefabAPI.InstantiateClone(swordBeam, "TerminusAbyssalBeam", true);
                AbyssalBeamPrefab.transform.localScale = new Vector3(6f, 3f, 2f);
                Transform sweetSpot = AbyssalBeamPrefab.transform.Find("SweetSpotBehavior");
                if (sweetSpot)
                    UnityEngine.Object.Destroy(sweetSpot.gameObject);
                ProjectileProximityBeamController beam = AbyssalBeamPrefab.GetComponent<ProjectileProximityBeamController>();
                if (beam)
                    UnityEngine.Object.Destroy(beam);
                // FMJ is already a piercing overlap beam with no destroy-on-hit.
                // Keep at least 2 targets so the beam always pierces 1 enemy.
                ProjectileOverlapAttack beamOverlap = AbyssalBeamPrefab.GetComponent<ProjectileOverlapAttack>();
                if (beamOverlap)
                    beamOverlap.maximumOverlapTargets = Mathf.Max(beamOverlap.maximumOverlapTargets, 2);
                DestroyOnTimer timer = AbyssalBeamPrefab.AddComponent<DestroyOnTimer>();
                timer.duration = 0.3f;
                ProjectileDamage beamDamage = AbyssalBeamPrefab.GetComponent<ProjectileDamage>();
                if (beamDamage)
                {
                    DamageTypeCombo beamCombo = new DamageTypeCombo(DamageType.Generic,
                        DamageTypeExtended.Generic, DamageSource.Primary);
                    beamCombo.AddModdedDamageType(TerminusDamageTypes.BeamHit);
                    beamDamage.damageType = beamCombo;
                }
                GameObject beamGhostSource = Addressables.LoadAssetAsync<GameObject>(
                    "RoR2/Base/Merc/EvisProjectileGhost.prefab").WaitForCompletion();
                if (beamGhostSource)
                {
                    GameObject beamGhost = PrefabAPI.InstantiateClone(beamGhostSource,
                        "TerminusAbyssalBeamGhost", false);
                    // The base ghost prefab keeps a spawn offset on its root.
                    // Clear it so the visual starts at the projectile origin.
                    beamGhost.transform.localPosition = Vector3.zero;
                    beamGhost.transform.localRotation = Quaternion.identity;
                    Transform ghostBase = beamGhost.transform.Find("Base");
                    if (ghostBase)
                    {
                        ghostBase.localPosition = Vector3.zero;
                        ghostBase.localRotation = Quaternion.identity;
                        ParticleSystemRenderer ghostRenderer =
                            ghostBase.GetComponent<ParticleSystemRenderer>();
                        Material trailMaterial = Addressables.LoadAssetAsync<Material>(
                            "RoR2/Base/LunarWisp/matLunarWispBombTrail.mat").WaitForCompletion();
                        if (ghostRenderer && trailMaterial)
                            ghostRenderer.material = trailMaterial;
                        ghostBase.localScale = new Vector3(2f, 1f, 4f);
                    }
                    ProjectileController beamController =
                        AbyssalBeamPrefab.GetComponent<ProjectileController>();
                    if (beamController)
                    {
#pragma warning disable CS0618 // Runtime-created ghost cannot use an addressable asset reference.
                        beamController.ghostPrefab = beamGhost;
                        beamController.ghostPrefabAddress = new AssetReferenceT<GameObject>("");
#pragma warning restore CS0618
                    }
                }
                Content.AddProjectilePrefab(AbyssalBeamPrefab);
            }
            Log.Message("Created the Terminus Abyssal Beam and Supernova projectiles.");
        }

        /// <summary>
        /// Fires an empowered axe beam with the same aim method as Calamity
        /// Blast/Bullet: aim at the first camera-ray hit, then fire from a
        /// point just in front of Terminus toward that hit point.
        /// </summary>
        internal static void FireAbyssalBeamFromAim(CharacterBody body, Ray rawAimRay,
            float damageCoefficient)
        {
            if (!body || !AbyssalBeamPrefab)
                return;
            Ray aimRay = CameraRigController.ModifyAimRayIfApplicable(rawAimRay, body.gameObject,
                out _);
            Vector3 cameraDirection = aimRay.direction.sqrMagnitude > 0.0001f
                ? aimRay.direction.normalized : body.gameObject.transform.forward;
            Vector3 flat = cameraDirection;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = body.gameObject.transform.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = Vector3.forward;
            flat.Normalize();
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
            Vector3 origin = body.corePosition +
                flat * (TerminusTuning.AbyssalBeamForwardOffset * sizeScale);
            Vector3 aimPoint = BeamAimPoint(aimRay, body);
            Vector3 toTarget = aimPoint - origin;
            Vector3 direction = toTarget.sqrMagnitude > 0.01f &&
                Vector3.Dot(toTarget.normalized, cameraDirection) > 0f
                ? toTarget.normalized : cameraDirection;
            float ritualMultiplier = TerminusAbyssalEmpowering.RitualDamageMultiplier(body);
            Log.Debug("Abilities", $"Abyssal beam origin={origin} aimPoint={aimPoint} " +
                $"dir={direction} damage={body.damage * damageCoefficient * ritualMultiplier:0.#}");
            ProjectileManager.instance.FireProjectile(AbyssalBeamPrefab, origin,
                Quaternion.LookRotation(direction), body.gameObject,
                body.damage * damageCoefficient * ritualMultiplier, 0f,
                body.RollCrit(), DamageColorIndex.Default, null,
                TerminusTuning.AbyssalAxeBeamSpeed);
        }

        /// <summary>First camera-ray hit, ignoring the owner's own hurtboxes.</summary>
        static Vector3 BeamAimPoint(Ray aimRay, CharacterBody body)
        {
            RaycastHit[] hits = Physics.RaycastAll(aimRay, 200f,
                LayerIndex.entityPrecise.mask | LayerIndex.world.mask, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            Vector3 point = aimRay.origin + aimRay.direction * 200f;
            HealthComponent ownHealth = body ? body.healthComponent : null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance >= bestDistance)
                    continue;
                HurtBox hurtBox = hits[i].collider
                    ? hits[i].collider.GetComponentInParent<HurtBox>() : null;
                if (hurtBox && hurtBox.healthComponent == ownHealth)
                    continue;
                bestDistance = hits[i].distance;
                point = hits[i].point;
            }
            return point;
        }

        internal static void FireAbyssalBeam(CharacterBody body, Vector3 origin, Vector3 direction,
            float damageCoefficient)
        {
            if (!body || !AbyssalBeamPrefab)
                return;
            Vector3 normalized = direction.sqrMagnitude > 0.0001f
                ? direction.normalized : body.gameObject.transform.forward;
            if (normalized.sqrMagnitude < 0.0001f)
                normalized = body.gameObject.transform.forward;
            float ritualMultiplier = TerminusAbyssalEmpowering.RitualDamageMultiplier(body);
            Log.Debug("Abilities", $"Abyssal beam origin={origin} dir={normalized} damage={body.damage * damageCoefficient * ritualMultiplier:0.#}");
            ProjectileManager.instance.FireProjectile(AbyssalBeamPrefab, origin,
                Quaternion.LookRotation(normalized), body.gameObject,
                body.damage * damageCoefficient * ritualMultiplier, 0f,
                body.RollCrit(), DamageColorIndex.Default, null,
                TerminusTuning.AbyssalAxeBeamSpeed);
        }

        internal static GameObject DecimationOrbFor(CharacterBody body)
        {
            return body && body.skinIndex >= 1 && DecimationOrbAbominablePrefab
                ? DecimationOrbAbominablePrefab : DecimationOrbPrefab;
        }

        internal static GameObject SupernovaOrbFor(CharacterBody body)
        {
            return body && body.skinIndex >= 1 && SupernovaOrbAbominablePrefab
                ? SupernovaOrbAbominablePrefab : SupernovaOrbPrefab;
        }

        static GameObject CreateOrb(GameObject source, string name, float radius, float procCoefficient, float homingTurnRate, Color? ghostTint, OrbKind kind)
        {
            bool decimation = kind == OrbKind.Decimation;
            bool supernova = kind == OrbKind.Supernova;
            bool plasma = decimation || supernova;
            float visualLifetime = supernova
                ? TerminusTuning.SupernovaProjectileLifetime
                : TerminusTuning.DecimationProjectileLifetime;

            GameObject orb = PrefabAPI.InstantiateClone(source, name, true);

            ProjectileController controller = orb.GetComponent<ProjectileController>();
            if (controller)
            {
                controller.procCoefficient = procCoefficient;
                controller.startSound = string.Empty;

                // Decimation uses the Mage plasma-bolt ghost, 25% smaller than
                // the vanilla ghost. Supernova uses a bigger, full-size ghost.
                // Blast keeps the Nullifier void orb look.
                GameObject voidGhost = Addressables.LoadAssetAsync<GameObject>(
                    plasma ? "RoR2/Base/Mage/MageLightningboltGhost.prefab"
                           : "RoR2/Base/Nullifier/NullifierPreBombGhost.prefab").WaitForCompletion();
                if (voidGhost)
                {
                    GameObject scaledGhost = PrefabAPI.InstantiateClone(voidGhost,
                        voidGhost.name + "TerminusOrb", false);
                    scaledGhost.transform.localScale *= supernova ? 1.2f : 0.75f;
                    if (plasma)
                    {
                        // Keep the projectile visual alive for the full flight
                        // lifetime instead of stopping at the stock 1s particle
                        // duration and leaving an invisible projectile.
                        ParticleSystem[] ghostParticles =
                            scaledGhost.GetComponentsInChildren<ParticleSystem>(true);
                        for (int i = 0; i < ghostParticles.Length; i++)
                        {
                            ParticleSystem.MainModule main = ghostParticles[i].main;
                            main.duration = visualLifetime;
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
                if (plasma)
                {
                    combo.AddModdedDamageType(TerminusDamageTypes.BlastHit);
                    if (decimation)
                        combo.AddModdedDamageType(TerminusDamageTypes.DecimationHit);
                    if (supernova)
                        combo.AddModdedDamageType(TerminusDamageTypes.SupernovaHit);
                }
                damage.damageType = combo;
            }

            ProjectileSimple simple = orb.GetComponent<ProjectileSimple>();
            if (simple)
            {
                simple.desiredForwardSpeed = supernova
                    ? TerminusTuning.SupernovaProjectileSpeed
                    : decimation ? TerminusTuning.DecimationProjectileSpeed : TerminusTuning.BlastSpeed;
                simple.lifetime = supernova
                    ? TerminusTuning.SupernovaProjectileLifetime + 0.25f
                    : decimation ? TerminusTuning.DecimationProjectileLifetime + 0.25f : 12f;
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
                // Always scale the explosion effect with the real blast radius.
                explosion.preserveExplosionScale = false;
                explosion.blastAttackerFiltering = AttackerFiltering.NeverHitSelf;
                explosion.falloffModel = BlastAttack.FalloffModel.None;
                explosion.destroyOnEnemy = true;
                explosion.destroyOnWorld = true;
                explosion.impactOnWorld = true;
                explosion.lifetime = supernova ? TerminusTuning.SupernovaProjectileLifetime
                    : decimation ? TerminusTuning.DecimationProjectileLifetime : 12f;
                explosion.lifetimeAfterImpact = 0f;
                explosion.childrenCount = 0;
                explosion.fireChildren = false;
                explosion.applyDot = false;
                explosion.impactEffect = null;
                explosion.explosionEffect = TerminusEffects.BlastExplosion;
                if (plasma)
                {
                    // Fallback skin colour even before the owner body is known.
                    GameObject skinExplosion = ghostTint.HasValue
                        ? TerminusEffects.BlastExplosionAbominable
                        : TerminusEffects.BlastExplosionDefault;
                    if (skinExplosion)
                        explosion.explosionEffect = skinExplosion;
                }
            }

            if (supernova)
            {
                if (!orb.GetComponent<TerminusSupernovaProjectile>())
                    orb.AddComponent<TerminusSupernovaProjectile>();
            }
            else if (decimation)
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
