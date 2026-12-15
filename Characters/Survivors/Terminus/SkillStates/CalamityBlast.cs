using EntityStates;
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
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Secondary);
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostSecondary);
            shotInterval = ShotInterval / Mathf.Max(0.01f, attackSpeedStat);
            nextShotTime = FirstShotDelay / Mathf.Max(0.01f, attackSpeedStat);
            StartAimMode(GetAimRay(), 1f);
            // Quick reversed return as the enter, then the shoot loop takes over.
            TerminusModelAnimator.PlayAt(characterBody, "Gesture, Override", "BlastEnter", 0.05f, 1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!isAuthority)
                return;

            if (!blastLoopStarted && fixedAge >= BlastEnterDuration)
            {
                blastLoopStarted = true;
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
            }

            if (!spentCharges)
            {
                spentCharges = true;
                TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
                int available = charges ? charges.Charges : 0;
                bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
                shotsRemaining = TerminusTuning.BlastBaseTracers + available;
                if (charges)
                    // The sequence drains one charge per shot; do not refill the pips.
                    charges.stockSyncSuppressedUntil = Time.time + shotsRemaining * shotInterval + 0.5f;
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
                TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
                if (charges)
                    charges.ConsumeOne();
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

        void FireOne(bool staggered)
        {
            Ray aimRay = GetAimRay();
            // The blast comes out of his left hand.
            string originBone = TerminusConfig.BlastOriginBone != null
                ? TerminusConfig.BlastOriginBone.Value : "l_finger1";
            // Older configs pinned l_hand; treat it as the registered hand entry.
            if (originBone == "l_hand")
                originBone = "SwingLeft";
            Transform leftHand = TerminusModelAnimator.FindChild(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindBone(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindChild(characterBody, "Muzzle");
            Vector3 origin = leftHand ? leftHand.position : aimRay.origin;
            // Push the muzzle out along the aim so the tracer does not start
            // inside the body when the hand is close to the chest.
            origin += aimRay.direction * TerminusTuning.BlastMuzzleForwardOffset;
            // BulletAttack resolves the muzzle through the ChildLocator, so use
            // the registered hand entry rather than a raw bone name.
            muzzleName = "SwingLeft";
            Log.Message($"Blast origin bone={(leftHand ? leftHand.name : "none")} origin={origin} aimOrigin={aimRay.origin} " +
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

            TerminusSounds.SetRTPC("ConsecutiveShot", TerminusModelAnimator.NextConsecutiveShot(characterBody));
            TerminusEffects.SpawnShake(origin, TerminusTuning.BlastShakeAmplitude, 0.1f, 25f);
            // Muzzle flash at the hand; the bullet itself is aimed from the camera ray.
            if (leftHand && TerminusEffects.MuzzleFlash)
                TerminusEffects.SpawnAttached(TerminusEffects.MuzzleFlash, leftHand,
                    Vector3.zero, Quaternion.identity);
            TerminusSounds.PlayCalamityFire(origin);
            FireHitscan(origin, aimRay, coefficient, proc, blastRadius, decimation);

            // Decimation's second hit follows a short stagger.
            if (!staggered && decimation)
                pendingSecondShot = fixedAge + TerminusTuning.DecimationStagger;
        }

        // True hitscan: a bullet, with splash only for Decimation.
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
            BulletAttack bullet = new BulletAttack
            {
                owner = gameObject,
                weapon = gameObject,
                origin = origin,
                aimVector = direction,
                maxDistance = 200f,
                radius = 0.35f,
                // Decimation applies its damage as a blast; the default is single target.
                damage = decimation ? 0f : damageStat * coefficient,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                damageColorIndex = DamageColorIndex.Default,
                procCoefficient = proc,
                force = 0f,
                falloffModel = BulletAttack.FalloffModel.None,
                isCrit = crit,
                hitMask = LayerIndex.entityPrecise.mask,
                stopperMask = LayerIndex.world.mask,
                tracerEffectPrefab = null,
                muzzleName = muzzleName,
                hitEffectPrefab = TerminusEffects.BlastExplosion
            };
            bullet.hitCallback += (BulletAttack attack, ref BulletAttack.BulletHit hitInfo) =>
            {
                Vector3 hitPoint = hitInfo.point;
                // Only Decimation deals AoE damage; the default hits one target.
                if (decimation)
                {
                    new BlastAttack
                    {
                        attacker = gameObject,
                        inflictor = gameObject,
                        baseDamage = damageStat * coefficient,
                        baseForce = 0f,
                        radius = blastRadius,
                        position = hitPoint,
                        procCoefficient = proc,
                        teamIndex = GetTeam(),
                        falloffModel = BlastAttack.FalloffModel.None,
                        damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                        crit = crit
                    }.Fire();
                }

                TerminusApoptosis.AddFromHit(characterBody, TerminusTuning.SeethingRageHitGain);
                if (healthComponent && characterBody)
                {
                    float heal = decimation
                        ? TerminusTuning.DecimationBlastHealFraction
                        : TerminusTuning.BlastHealFraction;
                    healthComponent.Heal(characterBody.maxHealth * heal, default);
                }
                TerminusSiphonMeter siphon = GetComponent<TerminusSiphonMeter>();
                if (siphon && !siphon.active)
                    siphon.AddMeter(TerminusTuning.BlastMeterRefund);
                return true;
            };
            // Our own tracer from the hand to the target, since the pooled
            // BulletAttack tracer does not start at the muzzle.
            Color tracerColor = characterBody && characterBody.skinIndex >= 1
                ? new Color(0.95f, 0.95f, 0.95f)
                : new Color(0.62f, 0.25f, 1f);
            Vector3 tracerEnd = origin + direction * 100f;
            RaycastHit tracerHit;
            if (Physics.Raycast(origin, direction, out tracerHit, 100f,
                LayerIndex.entityPrecise.mask | LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                tracerEnd = tracerHit.point;
            TerminusEffects.SpawnTracer(origin, tracerEnd, tracerColor);
            bullet.Fire();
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
