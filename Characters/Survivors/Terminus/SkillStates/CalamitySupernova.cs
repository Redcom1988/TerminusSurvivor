using EntityStates;
using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate M2: fire one big plasma orb. Spends every stored Calamity
    /// Charge; each spent charge adds damage and blast radius. Decimation
    /// raises its damage and blast radius further.
    /// </summary>
    public class CalamitySupernova : BaseSkillState
    {
        const float FirstShotDelay = 0.18f;
        const float RecoverDuration = 0.2f;

        float fireTime;
        float recoverTime;
        bool fired;
        bool loopStarted;
        bool returning;

        public override void OnEnter()
        {
            base.OnEnter();
            TerminusActionLock.TryCancelPrimary(gameObject);
            TerminusModelAnimator.ResetCombo(characterBody);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Secondary);
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostSecondary);
            float effectiveAttackSpeed = Mathf.Max(TerminusTuning.BlastMinAttackSpeed, attackSpeedStat);
            fireTime = FirstShotDelay / Mathf.Max(0.01f, effectiveAttackSpeed);
            StartAimMode(GetAimRay(), 1f);
            TerminusModelAnimator.PlayAt(characterBody, "Gesture, Override", "BlastEnter", 0.05f, 1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            // Observers play the same loop pose while the cast runs.
            if (!loopStarted && fixedAge >= fireTime)
            {
                loopStarted = true;
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
            }
            if (!isAuthority)
                return;

            if (!fired && fixedAge >= fireTime)
            {
                fired = true;
                recoverTime = fixedAge + RecoverDuration;
                Fire();
            }
            if (fired && fixedAge >= recoverTime)
            {
                returning = true;
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "BlastReturn", 0.1f);
                outer.SetNextStateToMain();
            }
        }

        public void RefreshAnimation()
        {
            if (returning)
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "BlastReturn", 0.1f);
            else if (loopStarted)
                TerminusModelAnimator.Play(characterBody, "Gesture, Override", "Blast", 0.1f);
            else
                TerminusModelAnimator.PlayAt(characterBody, "Gesture, Override", "BlastEnter", 0.05f, 1f);
        }

        void Fire()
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

            Vector3 aimPoint = AimPoint(aimRay);
            Vector3 toTarget = aimPoint - origin;
            Vector3 direction = toTarget.sqrMagnitude > 0.01f && Vector3.Dot(toTarget, aimRay.direction) > 0f
                ? toTarget.normalized
                : aimRay.direction;

            // Read the charges before spending them. Each spent charge raises
            // damage and radius. The server consumes the authoritative copy.
            TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
            int stored = charges ? charges.Charges : 0;
            if (charges && stored > 0)
            {
                if (!UnityEngine.Networking.NetworkServer.active)
                    charges.SpendAll();
                Networking.NetServerActions.SendConsumeCharge(characterBody, stored);
            }

            bool decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
            float coefficient = TerminusTuning.SupernovaDamageCoefficient +
                stored * TerminusTuning.SupernovaDamagePerCharge;
            if (decimation)
                coefficient *= TerminusTuning.SupernovaDecimationDamageMultiplier;
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            bool raging = rage != null && rage.RageBonus > 0f;
            int consecutiveShot = TerminusModelAnimator.NextConsecutiveShot(characterBody);

            TerminusEffects.SpawnShake(origin, TerminusTuning.BlastShakeAmplitude, 0.1f, 25f);
            if (leftHand && TerminusEffects.MuzzleFlash)
                TerminusEffects.SpawnAttached(TerminusEffects.MuzzleFlash, leftHand,
                    Vector3.zero, Quaternion.identity);
            Networking.NetVfxSpawn.Send(characterBody, 1, consecutiveShot,
                Vector3.zero, Quaternion.identity, Vector3.one);
            TerminusSounds.PlayCalamityFire(characterBody, origin, consecutiveShot);

            GameObject prefab = Projectiles.SupernovaOrbFor(characterBody);
            if (!prefab)
                return;
            ProjectileManager.instance.FireProjectile(new FireProjectileInfo
            {
                projectilePrefab = prefab,
                position = origin,
                rotation = Quaternion.LookRotation(direction),
                owner = gameObject,
                damage = damageStat * coefficient,
                force = 0f,
                crit = RollCrit(),
                damageColorIndex = DamageColorIndex.Default,
                comboNumber = Projectiles.PackCombo(characterBody, raging, stored, decimation)
            });
            Log.Debug("Abilities", $"Supernova fired charges={stored} decimation={decimation} " +
                $"coefficient={coefficient:0.##} origin={origin} dir={direction} " +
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
            if (!returning)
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
