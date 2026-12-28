using EntityStates;
using R2API;
using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// M2: fires one orb of 200% damage, plus one per stored Calamity Charge,
    /// one at a time. The shot interval scales with attack speed.
    /// </summary>
    public class CalamityBlast : BaseSkillState
    {
        float ShotInterval => TerminusTuning.BlastShotInterval;
        // Wait for the enter animation to raise the hand before the first shot.
        const float FirstShotDelay = 0.18f;
        const float RecoverDuration = 0.1f;

        float shotInterval;
        float nextShotTime;
        int shotsRemaining;
        int shotsFired;
        bool spentCharges;
        bool returningBlast;
        bool blastLoopStarted;
        const float BlastEnterDuration = 0.18f;

        public override void OnEnter()
        {
            base.OnEnter();
            TerminusActionLock.TryCancelPrimary(gameObject);
            TerminusModelAnimator.ResetCombo(characterBody);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Secondary);
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostSecondary);
            float effectiveAttackSpeed = Mathf.Max(TerminusTuning.BlastMinAttackSpeed, attackSpeedStat);
            shotInterval = Mathf.Max(TerminusTuning.BlastMinShotInterval, ShotInterval / effectiveAttackSpeed);
            nextShotTime = FirstShotDelay / Mathf.Max(0.01f, effectiveAttackSpeed);
            StartAimMode(GetAimRay(), 1f);
            // Quick reversed return as the enter, then the shoot loop takes over.
            TerminusModelAnimator.PlayAt(characterBody, "Gesture, Override", "BlastEnter", 0.05f, 1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            // Observers play the same loop pose while the volley runs.
            if (!blastLoopStarted && fixedAge >= BlastEnterDuration)
            {
                blastLoopStarted = true;
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
            }
            if (!isAuthority)
                return;
            if (characterBody && characterBody.isSprinting)
                characterBody.isSprinting = false;

            if (!spentCharges)
            {
                spentCharges = true;
                TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
                int available = charges ? charges.Charges : 0;
                bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
                shotsRemaining = TerminusTuning.BlastBaseTracers + available;
                if (charges)
                {
                    // The sequence drains one charge per shot; do not refill the
                    // pips or overwrite the optimistic local drain while it runs.
                    charges.stockSyncSuppressedUntil = Time.time + shotsRemaining * shotInterval + 0.5f;
                    charges.mirrorSuppressedUntil = Time.time + shotsRemaining * shotInterval + 1f;
                }
                Log.Debug("Abilities", $"Blast sequence shots={shotsRemaining} available={available} decimation={decimation}");
            }

            if (shotsRemaining > 0 && fixedAge >= nextShotTime)
            {
                FireOne();
                shotsRemaining--;
                shotsFired++;
                // One charge per shot, so the pips drain with the volley.
                // The owner previews the drain; the server consumes authoritatively.
                TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
                if (charges)
                {
                    if (!UnityEngine.Networking.NetworkServer.active)
                        charges.ConsumeOne();
                    Networking.NetServerActions.SendConsumeCharge(characterBody);
                }
                nextShotTime = fixedAge + shotInterval;
            }

            if (shotsRemaining <= 0 && fixedAge >= nextShotTime + RecoverDuration)
            {
                returningBlast = true;
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "BlastReturn", 0.1f);
                outer.SetNextStateToMain();
            }
        }

        string muzzleName = string.Empty;
        int currentConsecutiveShot = 1;

        public void RefreshAnimation()
        {
            if (returningBlast)
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "BlastReturn", 0.1f);
            else if (blastLoopStarted)
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
            else
                TerminusModelAnimator.PlayAt(characterBody, "Gesture, Override", "BlastEnter", 0.05f, 1f);
        }

        void FireOne()
        {
            Ray aimRay = GetAimRay();
            // The blast comes out of his left hand.
            string originBone = "l_finger1";
            Transform leftHand = TerminusModelAnimator.FindChild(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindBone(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindChild(characterBody, "Muzzle");
            Vector3 origin = leftHand ? leftHand.position : aimRay.origin;
            // BulletAttack resolves the tracer start from the ChildLocator entry
            // of this name, registered on the Commando model root in prefab setup.
            muzzleName = "TerminusBlastMuzzle";
            Log.Debug("Abilities", $"Blast origin bone={(leftHand ? leftHand.name : "none")} origin={origin} aimOrigin={aimRay.origin} " +
                $"tracer={(TerminusEffects.BlastTracer ? TerminusEffects.BlastTracer.name : "none")} muzzle={muzzleName}");

            bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
            float coefficient = TerminusTuning.BlastDamageCoefficient;
            float proc = TerminusTuning.BlastProcCoefficient;
            float blastRadius = TerminusTuning.BlastRadius;

            currentConsecutiveShot = TerminusModelAnimator.NextConsecutiveShot(characterBody);
            TerminusEffects.SpawnShake(origin, TerminusTuning.BlastShakeAmplitude, 0.1f, 25f);
            // Muzzle flash at the hand; the bullet itself is aimed from the camera ray.
            if (leftHand && TerminusEffects.MuzzleFlash)
                TerminusEffects.SpawnAttached(TerminusEffects.MuzzleFlash, leftHand,
                    Vector3.zero, Quaternion.identity);
            Networking.NetVfxSpawn.Send(characterBody, 1, currentConsecutiveShot,
                Vector3.zero, Quaternion.identity, Vector3.one);
            TerminusSounds.PlayCalamityFire(characterBody, origin, currentConsecutiveShot);
            if (decimation)
                FireDecimationProjectile(origin, aimRay, coefficient, proc);
            else
                FireHitscan(origin, aimRay, coefficient, proc, blastRadius);
        }

        // Normal Calamity Blast is hitscan. Decimation fires a real projectile.
        void FireHitscan(Vector3 origin, Ray aimRay, float coefficient, float proc,
            float blastRadius)
        {
            // Aim at what the camera ray hits, then fire from the hand toward it,
            // so the hand offset does not cause parallax misses.
            Vector3 aimPoint = AimPoint(aimRay);
            Vector3 toTarget = aimPoint - origin;
            Vector3 direction = toTarget.sqrMagnitude > 0.01f && Vector3.Dot(toTarget, aimRay.direction) > 0f
                ? toTarget.normalized
                : aimRay.direction;
            bool crit = RollCrit();
            bool raging = GetComponent<TerminusSeethingRage>() is TerminusSeethingRage rage &&
                rage.RageBonus > 0f;
            GameObject tracerPrefab = TerminusEffects.BlastTracerFor(characterBody, raging);
            GameObject impactPrefab = TerminusEffects.BlastExplosionFor(characterBody, raging);
            float sizeScale = characterBody ? Mathf.Max(1f, characterBody.currentScale) : 1f;
            Log.Debug("Abilities", $"Blast tracer={(tracerPrefab ? tracerPrefab.name : "none")} " +
                $"skin={(characterBody ? characterBody.skinIndex.ToString() : "none")} rage={raging} " +
                $"sizeScale={sizeScale:0.##}");
            BulletAttack bullet = new BulletAttack
            {
                owner = gameObject,
                weapon = gameObject,
                origin = origin,
                aimVector = direction,
                maxDistance = 200f,
                radius = TerminusTuning.BlastHitRadius,
                smartCollision = true,
                damage = damageStat * coefficient *
                    TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody),
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                damageColorIndex = DamageColorIndex.Default,
                procCoefficient = proc,
                force = 0f,
                falloffModel = BulletAttack.FalloffModel.None,
                isCrit = crit,
                // Single-target: stop at the first enemy or world hit, never pierce.
                stopperMask = LayerIndex.world.mask | LayerIndex.entityPrecise.mask,
                hitMask = LayerIndex.entityPrecise.mask | LayerIndex.world.mask,
                tracerEffectPrefab = tracerPrefab,
                muzzleName = muzzleName,
                hitEffectPrefab = null
            };
            bullet.AddModdedDamageType(TerminusDamageTypes.BlastHit);
            bullet.hitCallback += (BulletAttack attack, ref BulletAttack.BulletHit hitInfo) =>
            {
                Vector3 hitPoint = hitInfo.point;
                // Spawn the impact ourselves so its visual scale follows
                // Seething Rage size, unlike BulletAttack's fixed-scale effect.
                if (impactPrefab)
                {
                    Quaternion impactRotation = hitInfo.surfaceNormal.sqrMagnitude > 0.0001f
                        ? Quaternion.LookRotation(hitInfo.surfaceNormal)
                        : Quaternion.identity;
                    TerminusEffects.Spawn(impactPrefab, hitPoint, impactRotation, sizeScale);
                }
                // World hits spawn the impact effect, but they are not enemy
                // hits: do not grant AoE, healing, Apoptosis or meter.
                bool hitEnemy = hitInfo.hitHurtBox && hitInfo.hitHurtBox.healthComponent;
                if (hitEnemy && !UnityEngine.Networking.NetworkServer.active)
                {
                    // Keep the owner's Siphon HUD responsive; the server event
                    // applies the authoritative meter and rewards.
                    TerminusAbyssalEnergyMeter.RefundHitEnergy(characterBody, 1,
                        TerminusTuning.BlastMeterRefundFraction);
                }

                TerminusSounds.PlayCalamityImpact(characterBody, hitPoint, currentConsecutiveShot);
                Networking.NetVfxSpawn.Send(characterBody, 7, currentConsecutiveShot, hitPoint,
                    Quaternion.identity, Vector3.one);
                Log.Debug("Abilities", $"Blast hit enemy={(hitEnemy ? hitInfo.hitHurtBox.healthComponent.name : "world")} " +
                    $"server={UnityEngine.Networking.NetworkServer.active} authority={isAuthority}");
                // Return false so BulletAttack stops at this first hit. Returning
                // true made the shot pierce every enemy and wall along the line.
                return false;
            };
            bullet.Fire();
        }

        // Decimation: fire a MageLightningbolt-style projectile. It explodes
        // on both enemy and terrain hits through ProjectileImpactExplosion and
        // carries BlastHit + DecimationHit on its ProjectileDamage.
        void FireDecimationProjectile(Vector3 handOrigin, Ray aimRay, float coefficient, float proc)
        {
            // Spawn on the camera aim ray near Terminus's front so the projectile
            // travels exactly through the crosshair and close targets do not
            // produce a steep, wild launch angle.
            Ray cameraRay = CameraRigController.ModifyAimRayIfApplicable(aimRay, gameObject, out _);
            Vector3 direction = cameraRay.direction.sqrMagnitude > 0.0001f
                ? cameraRay.direction.normalized : aimRay.direction;
            Vector3 flat = direction;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = transform.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = Vector3.forward;
            flat.Normalize();
            float sizeScale = characterBody
                ? TerminusSeethingRage.RangeScaleFactor(characterBody) : 1f;
            Vector3 frontAnchor = (characterBody ? characterBody.corePosition
                : transform.position + Vector3.up) +
                flat * (TerminusTuning.DecimationProjectileForwardOffset * sizeScale);
            float depth = Mathf.Max(0.5f, Vector3.Dot(frontAnchor - cameraRay.origin, direction));
            Vector3 origin = cameraRay.origin + direction * depth;
            GameObject prefab = Projectiles.DecimationOrbFor(characterBody);
            if (!prefab)
                return;
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            bool raging = rage != null && rage.RageBonus > 0f;
            byte projectileFlags = Projectiles.PackCombo(characterBody, raging, 0, false);
            ProjectileManager.instance.FireProjectile(new FireProjectileInfo
            {
                projectilePrefab = prefab,
                position = origin,
                rotation = Quaternion.LookRotation(direction),
                owner = gameObject,
                damage = damageStat * coefficient *
                    TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody),
                force = 0f,
                crit = RollCrit(),
                damageColorIndex = DamageColorIndex.Default,
                comboNumber = projectileFlags
            });
            Log.Debug("Abilities", $"Decimation projectile origin={origin} dir={direction} " +
                $"hand={handOrigin} speed={TerminusTuning.DecimationProjectileSpeed} radius={TerminusTuning.DecimationBlastRadius:0.##} " +
                $"server={UnityEngine.Networking.NetworkServer.active} authority={isAuthority}");
        }

        /// <summary>First point the camera ray hits, ignoring Terminus himself.</summary>
        Vector3 AimPoint(Ray aimRay)
        {
            RaycastHit[] hits = Physics.RaycastAll(aimRay, 200f,
                LayerIndex.entityPrecise.mask | LayerIndex.world.mask, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            Vector3 point = aimRay.origin + aimRay.direction * 200f;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance >= bestDistance)
                    continue;
                HurtBox hurtBox = hits[i].collider
                    ? hits[i].collider.GetComponentInParent<HurtBox>() : null;
                if (hurtBox && hurtBox.healthComponent == healthComponent)
                    continue;
                bestDistance = hits[i].distance;
                point = hits[i].point;
            }
            return point;
        }

        public override void OnExit()
        {
            // The return clip keeps playing after the state ends.
            if (!returningBlast)
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Empty", 0.1f);
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Secondary);
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
