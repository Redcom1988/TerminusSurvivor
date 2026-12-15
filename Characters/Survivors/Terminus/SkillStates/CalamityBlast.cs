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
        const float FirstShotDelay = 0.05f;
        const float RecoverDuration = 0.1f;

        float shotInterval;
        float nextShotTime;
        int shotsRemaining;
        int shotsFired;
        bool spentCharges;

        public override void OnEnter()
        {
            base.OnEnter();
            TerminusActionLock.TryCancelPrimary(gameObject);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Secondary);
            TerminusSeethingRage.ApplyOverchargeCost(characterBody);
            shotInterval = ShotInterval / Mathf.Max(0.01f, attackSpeedStat);
            nextShotTime = FirstShotDelay / Mathf.Max(0.01f, attackSpeedStat);
            StartAimMode(GetAimRay(), 1f);
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!isAuthority)
                return;

            if (!spentCharges)
            {
                spentCharges = true;
                TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
                int spent = charges ? charges.SpendAll() : 0;
                bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
                shotsRemaining = TerminusTuning.BlastBaseTracers + spent;
                Log.Debug("Abilities", $"Blast sequence orbs={shotsRemaining} spent={spent} decimation={decimation}");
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
                // Decimation fires its second hit 0.075s later, within the same grace.
                nextShotTime = fixedAge + shotInterval;
            }

            if (shotsRemaining <= 0 && fixedAge >= nextShotTime + RecoverDuration)
                outer.SetNextStateToMain();
        }

        float pendingSecondShot = -1f;

        void FireOne(bool staggered)
        {
            Ray aimRay = GetAimRay();
            // The blast comes out of his left hand.
            Transform leftHand = TerminusModelAnimator.FindBone(characterBody, "l_hand");
            Vector3 origin = leftHand ? leftHand.position : aimRay.origin;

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
            // Aim at what the camera ray actually hits, then fire from the hand
            // toward that point, so the hand offset does not cause parallax misses.
            Vector3 aimPoint = AimPoint(aimRay);
            Vector3 toTarget = aimPoint - origin;
            // A very close target can be behind the hand; never shoot backwards.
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
                damage = damageStat * coefficient,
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
                    baseDamage = damageStat * coefficient * 0.5f,
                    baseForce = 0f,
                    radius = blastRadius,
                    position = hitPoint,
                    procCoefficient = proc * 0.5f,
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
                HealthComponent hitHealth = hits[i].collider
                    ? hits[i].collider.GetComponentInParent<HealthComponent>() : null;
                if (hitHealth && hitHealth == healthComponent)
                    continue;
                bestDistance = hits[i].distance;
                point = hits[i].point;
            }
            return point;
        }

        public override void OnExit()
        {
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Secondary);
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
