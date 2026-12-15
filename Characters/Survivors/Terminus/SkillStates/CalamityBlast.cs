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
            TerminusSeethingRage.ApplyOverchargeCost(characterBody);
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

        void FireOne(bool staggered)
        {
            Ray aimRay = GetAimRay();
            // The blast comes out of his left hand.
            string originBone = TerminusConfig.BlastOriginBone != null
                ? TerminusConfig.BlastOriginBone.Value : "l_hand";
            Transform leftHand = TerminusModelAnimator.FindBone(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindChild(characterBody, "Muzzle");
            Vector3 origin = leftHand ? leftHand.position : aimRay.origin;
            Log.Message($"Blast origin bone={(leftHand ? leftHand.name : "none")} origin={origin} aimOrigin={aimRay.origin}");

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

        // True hitscan: a bullet with a small splash at the hit point.
        void FireHitscan(Vector3 origin, Ray aimRay, float coefficient, float proc,
            float blastRadius, bool decimation)
        {
            // The bullet leaves the (scaled) left hand, aimed along the camera ray.
            bool crit = RollCrit();
            BulletAttack bullet = new BulletAttack
            {
                owner = gameObject,
                weapon = gameObject,
                origin = origin,
                aimVector = aimRay.direction,
                maxDistance = 200f,
                radius = 0.35f,
                // The hit callback applies all damage once, as a blast.
                damage = 0f,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary),
                damageColorIndex = DamageColorIndex.Default,
                procCoefficient = proc,
                force = 0f,
                falloffModel = BulletAttack.FalloffModel.None,
                isCrit = crit,
                hitMask = LayerIndex.entityPrecise.mask,
                stopperMask = LayerIndex.world.mask,
                tracerEffectPrefab = TerminusEffects.BlastTracer,
                hitEffectPrefab = TerminusEffects.BlastExplosion
            };
            bullet.hitCallback += (BulletAttack attack, ref BulletAttack.BulletHit hitInfo) =>
            {
                Vector3 hitPoint = hitInfo.point;
                // The hit effect prefab already covers the impact VFX, on ground too.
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
            bullet.Fire();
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
