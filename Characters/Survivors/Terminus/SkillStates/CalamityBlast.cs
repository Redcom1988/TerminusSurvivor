using EntityStates;
using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// M2: fires 2 orbs plus one per stored Calamity Charge (max 6).
    /// Spends every charge.
    /// </summary>
    public class CalamityBlast : BaseSkillState
    {
        const float BaseDuration = 0.35f;

        float duration;
        bool fired;

        public override void OnEnter()
        {
            base.OnEnter();
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Secondary);
            duration = BaseDuration / Mathf.Max(0.01f, attackSpeedStat);
            StartAimMode(GetAimRay(), 1f);
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!isAuthority)
                return;
            if (!fired && fixedAge >= 0.08f)
            {
                fired = true;
                Fire();
            }
            if (fixedAge >= duration)
                outer.SetNextStateToMain();
        }

        void Fire()
        {
            Ray aimRay = GetAimRay();
            Quaternion baseRotation = Util.QuaternionSafeLookRotation(aimRay.direction);

            TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
            int spent = charges ? charges.SpendAll() : 0;
            int maxOrbs = charges
                ? TerminusTuning.BlastBaseOrbs + charges.MaxCharges
                : TerminusTuning.BlastMaxOrbs;
            int orbCount = Mathf.Min(maxOrbs, TerminusTuning.BlastBaseOrbs + spent);

            bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
            GameObject prefab = decimation ? Projectiles.DecimationOrbPrefab : Projectiles.BlastOrbPrefab;
            if (!prefab)
                prefab = Projectiles.BlastOrbPrefab;
            if (!prefab)
                return;

            DamageTypeCombo damageType = new DamageTypeCombo(DamageType.Generic,
                DamageTypeExtended.Generic, DamageSource.Secondary);

            Log.Debug("Abilities", $"Blast orbs={orbCount} spent={spent} decimation={decimation}");
            TerminusSounds.PlayCalamityFire(aimRay.origin);

            for (int i = 0; i < orbCount; i++)
            {
                Quaternion rotation = baseRotation *
                    Quaternion.AngleAxis(UnityEngine.Random.Range(-3f, 3f), Vector3.up) *
                    Quaternion.AngleAxis(UnityEngine.Random.Range(-2f, 2f), Vector3.right);

                ProjectileManager.instance.FireProjectile(
                    prefab,
                    aimRay.origin,
                    rotation,
                    gameObject,
                    damageStat * TerminusTuning.BlastDamageCoefficient,
                    0f,
                    RollCrit(),
                    DamageColorIndex.Default,
                    null,
                    -1f,
                    damageType);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }

        public override void OnExit()
        {
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Secondary);
            base.OnExit();
        }
    }
}
