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
                shotsRemaining = TerminusTuning.BlastBaseOrbs + spent;
                Log.Debug("Abilities", $"Blast sequence orbs={shotsRemaining} spent={spent} decimation={decimation}");
            }

            if (shotsRemaining > 0 && fixedAge >= nextShotTime)
            {
                FireOne();
                shotsRemaining--;
                shotsFired++;
                nextShotTime = fixedAge + shotInterval;
            }

            if (shotsRemaining <= 0 && fixedAge >= nextShotTime + RecoverDuration)
                outer.SetNextStateToMain();
        }

        void FireOne()
        {
            Ray aimRay = GetAimRay();
            // The blast comes out of his left hand.
            Transform leftHand = TerminusModelAnimator.FindBone(characterBody, "l_hand");
            Vector3 origin = leftHand ? leftHand.position : aimRay.origin;
            Quaternion rotation = Util.QuaternionSafeLookRotation(aimRay.direction) *
                Quaternion.AngleAxis(UnityEngine.Random.Range(-3f, 3f), Vector3.up) *
                Quaternion.AngleAxis(UnityEngine.Random.Range(-2f, 2f), Vector3.right);

            bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
            GameObject prefab = decimation ? Projectiles.DecimationOrbPrefab : Projectiles.BlastOrbPrefab;
            if (!prefab)
                prefab = Projectiles.BlastOrbPrefab;
            if (!prefab)
                return;

            int orbsPerShot = decimation ? TerminusTuning.DecimationOrbsPerShot : 1;
            float coefficient = decimation
                ? TerminusTuning.DecimationBlastDamageCoefficient
                : TerminusTuning.BlastDamageCoefficient;

            TerminusSounds.PlayCalamityFire(origin);
            for (int i = 0; i < orbsPerShot; i++)
            {
                Quaternion orbRotation = rotation *
                    Quaternion.AngleAxis(UnityEngine.Random.Range(-3f, 3f), Vector3.up) *
                    Quaternion.AngleAxis(UnityEngine.Random.Range(-2f, 2f), Vector3.right);
                ProjectileManager.instance.FireProjectile(
                    prefab,
                    origin,
                    orbRotation,
                    gameObject,
                    damageStat * coefficient,
                    0f,
                    RollCrit(),
                    DamageColorIndex.Default,
                    null,
                    -1f,
                    new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Secondary));
            }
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
