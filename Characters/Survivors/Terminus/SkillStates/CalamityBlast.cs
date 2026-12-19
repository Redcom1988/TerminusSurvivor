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

            if (pendingSecondShot >= 0f && fixedAge >= pendingSecondShot)
            {
                pendingSecondShot = -1f;
                FireOne(staggered: true);
            }

            if (shotsRemaining > 0 && fixedAge >= nextShotTime)
            {
                FireOne(staggered: false);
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

        float pendingSecondShot = -1f;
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

        void FireOne(bool staggered)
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
            float coefficient = decimation
                ? TerminusTuning.DecimationBlastDamageCoefficient
                : TerminusTuning.BlastDamageCoefficient;
            float proc = decimation
                ? TerminusTuning.DecimationTracerProcCoefficient
                : TerminusTuning.BlastProcCoefficient;
            float blastRadius = decimation
                ? TerminusTuning.DecimationBlastRadius
                : TerminusTuning.BlastRadius;

            currentConsecutiveShot = TerminusModelAnimator.NextConsecutiveShot(characterBody);
            TerminusEffects.SpawnShake(origin, TerminusTuning.BlastShakeAmplitude, 0.1f, 25f);
            // Muzzle flash at the hand; the bullet itself is aimed from the camera ray.
            if (leftHand && TerminusEffects.MuzzleFlash)
                TerminusEffects.SpawnAttached(TerminusEffects.MuzzleFlash, leftHand,
                    Vector3.zero, Quaternion.identity);
            Networking.NetVfxSpawn.Send(characterBody, 1, currentConsecutiveShot,
                Vector3.zero, Quaternion.identity, Vector3.one);
            TerminusSounds.PlayCalamityFire(characterBody, origin, currentConsecutiveShot);
            FireHitscan(origin, aimRay, coefficient, proc, blastRadius, decimation);

            // Decimation's second hit follows a short stagger. Never let the
            // stagger outlast the next shot, or the next shot would overwrite it.
            if (!staggered && decimation)
                pendingSecondShot = fixedAge + Mathf.Min(TerminusTuning.DecimationStagger, shotInterval * 0.75f);
        }

        // True hitscan. Normal Blast uses BulletAttack; Decimation resolves the
        // impact point directly and fires a BlastAttack, so its AoE always runs.
        void FireHitscan(Vector3 origin, Ray aimRay, float coefficient, float proc,
            float blastRadius, bool decimation)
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
            if (decimation)
            {
                FireDecimationBlast(origin, direction, coefficient, proc, blastRadius, crit,
                    tracerPrefab, impactPrefab, sizeScale);
                return;
            }

            BulletAttack bullet = new BulletAttack
            {
                owner = gameObject,
                weapon = gameObject,
                origin = origin,
                aimVector = direction,
                maxDistance = 200f,
                radius = TerminusTuning.BlastHitRadius,
                smartCollision = true,
                damage = damageStat * coefficient,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                damageColorIndex = DamageColorIndex.Default,
                procCoefficient = proc,
                force = 0f,
                falloffModel = BulletAttack.FalloffModel.None,
                isCrit = crit,
                hitMask = LayerIndex.entityPrecise.mask | LayerIndex.world.mask,
                stopperMask = LayerIndex.world.mask,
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
                    TerminusSiphonMeter localSiphon = GetComponent<TerminusSiphonMeter>();
                    if (localSiphon && !localSiphon.active)
                        localSiphon.AddMeter(TerminusTuning.BlastMeterRefundPoints);
                }

                TerminusSounds.PlayCalamityImpact(characterBody, hitPoint, currentConsecutiveShot);
                Networking.NetVfxSpawn.Send(characterBody, 7, currentConsecutiveShot, hitPoint,
                    Quaternion.identity, Vector3.one);
                Log.Debug("Abilities", $"Blast hit enemy={(hitEnemy ? hitInfo.hitHurtBox.healthComponent.name : "world")} " +
                    $"server={UnityEngine.Networking.NetworkServer.active} authority={isAuthority}");
                return true;
            };
            bullet.Fire();
        }

        // Decimation: find the first world or enemy hit with the same forgiving
        // sphere-cast radius as Blast, then explode there. The blast is fired
        // directly so nearby enemies always take damage and Blight.
        void FireDecimationBlast(Vector3 origin, Vector3 direction, float coefficient, float proc,
            float blastRadius, bool crit, GameObject tracerPrefab, GameObject impactPrefab, float sizeScale)
        {
            const float maxDistance = 200f;
            Vector3 endPoint = origin + direction * maxDistance;
            RaycastHit[] hits = Physics.SphereCastAll(origin, TerminusTuning.BlastHitRadius, direction,
                maxDistance, LayerIndex.entityPrecise.mask | LayerIndex.world.mask,
                QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            bool found = false;
            RaycastHit bestHit = default(RaycastHit);
            for (int i = 0; i < hits.Length; i++)
            {
                HurtBox hurtBox = hits[i].collider ? hits[i].collider.GetComponent<HurtBox>() : null;
                if (hurtBox && hurtBox.healthComponent == healthComponent)
                    continue;
                if (hits[i].distance < bestDistance)
                {
                    bestDistance = hits[i].distance;
                    bestHit = hits[i];
                    found = true;
                }
            }
            bool hitEnemy = false;
            if (found)
            {
                endPoint = bestHit.distance > 0f ? bestHit.point : origin + direction * maxDistance;
                HurtBox hurtBox = bestHit.collider ? bestHit.collider.GetComponent<HurtBox>() : null;
                hitEnemy = hurtBox && hurtBox.healthComponent && hurtBox.healthComponent != healthComponent;
                if (impactPrefab)
                {
                    Quaternion impactRotation = bestHit.normal.sqrMagnitude > 0.0001f
                        ? Quaternion.LookRotation(bestHit.normal)
                        : Quaternion.identity;
                    TerminusEffects.Spawn(impactPrefab, endPoint, impactRotation, sizeScale);
                }
            }
            if (tracerPrefab)
            {
                EffectData tracerData = new EffectData
                {
                    origin = endPoint,
                    start = origin
                };
                ChildLocator childLocator = characterBody && characterBody.modelLocator &&
                    characterBody.modelLocator.modelTransform
                    ? characterBody.modelLocator.modelTransform.GetComponent<ChildLocator>() : null;
                int muzzleIndex = childLocator ? childLocator.FindChildIndex(muzzleName) : -1;
                tracerData.SetChildLocatorTransformReference(gameObject, muzzleIndex);
                EffectManager.SpawnEffect(tracerPrefab, tracerData, true);
            }

            if (hitEnemy)
            {
                BlastAttack blast = new BlastAttack
                {
                    attacker = gameObject,
                    inflictor = gameObject,
                    baseDamage = damageStat * coefficient,
                    baseForce = 0f,
                    radius = blastRadius,
                    position = endPoint,
                    procCoefficient = proc,
                    teamIndex = characterBody && characterBody.teamComponent
                        ? characterBody.teamComponent.teamIndex : TeamIndex.Player,
                    falloffModel = BlastAttack.FalloffModel.None,
                    damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                    crit = crit,
                    attackerFiltering = AttackerFiltering.NeverHitSelf
                };
                blast.AddModdedDamageType(TerminusDamageTypes.BlastHit);
                blast.AddModdedDamageType(TerminusDamageTypes.DecimationBlight);
                blast.Fire();
            }

            TerminusSounds.PlayCalamityImpact(characterBody, endPoint, currentConsecutiveShot);
            Networking.NetVfxSpawn.Send(characterBody, 7, currentConsecutiveShot, endPoint,
                Quaternion.identity, Vector3.one);
            Log.Debug("Abilities", $"Decimation blast hitEnemy={hitEnemy} point={endPoint} " +
                $"radius={blastRadius:0.##} server={UnityEngine.Networking.NetworkServer.active} authority={isAuthority}");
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
