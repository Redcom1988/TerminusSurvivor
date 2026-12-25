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
    /// Charge; each spent charge adds damage and blast radius. With the
    /// Decimation talent, it fires two weaker orbs in a short stagger.
    /// </summary>
    public class CalamitySupernova : BaseSkillState
    {
        const float FirstShotDelay = 0.18f;
        const float RecoverDuration = 0.2f;

        float fireTime;
        float recoverTime;
        float nextOrbTime;
        int pendingOrbs;
        int storedCharges;
        bool decimation;
        bool raging;
        bool volleyStarted;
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
            recoverTime = float.MaxValue;
            // Do not let SyncStock refill the base stock pip during the
            // 0.18s windup before the charges are spent, or the leftover pip
            // allows a second free cast immediately.
            TerminusCalamityCharge stockCharges = GetComponent<TerminusCalamityCharge>();
            if (isAuthority && stockCharges)
            {
                stockCharges.stockSyncSuppressedUntil = Time.time + fireTime + 0.25f;
                stockCharges.mirrorSuppressedUntil = Time.time + fireTime + 0.75f;
            }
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
            if (characterBody && characterBody.isSprinting)
                characterBody.isSprinting = false;

            if (!volleyStarted && fixedAge >= fireTime)
            {
                volleyStarted = true;
                StartVolley();
            }
            if (pendingOrbs > 0 && fixedAge >= nextOrbTime)
            {
                FireOrb();
                pendingOrbs--;
                nextOrbTime = fixedAge + TerminusTuning.SupernovaDecimationStagger;
                if (pendingOrbs <= 0)
                    recoverTime = fixedAge + RecoverDuration;
            }
            if (volleyStarted && pendingOrbs <= 0 && fixedAge >= recoverTime)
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

        void StartVolley()
        {
            decimation = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Decimation);
            pendingOrbs = decimation
                ? Mathf.Max(1, TerminusTuning.SupernovaDecimationProjectiles) : 1;
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            raging = rage != null && rage.RageBonus > 0f;

            // Read the charges before spending them. The whole volley shares
            // the stored charge count; the server consumes the authoritative copy.
            TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
            storedCharges = charges ? charges.Charges : 0;
            if (charges && storedCharges > 0 && !UnityEngine.Networking.NetworkServer.active)
                charges.SpendAll();
            // Spend all server charges. SendConsumeCharge clamps its count, so
            // high item-stack charges were left behind and allowed a free recast.
            Networking.NetServerActions.SendSpendAllCharges(characterBody);
            if (characterBody && characterBody.skillLocator && characterBody.skillLocator.secondary)
                characterBody.skillLocator.secondary.stock = 0;
            nextOrbTime = fixedAge;
            Log.Debug("Abilities", $"Supernova volley orbs={pendingOrbs} charges={storedCharges} " +
                $"decimation={decimation} server={UnityEngine.Networking.NetworkServer.active}");
        }

        void FireOrb()
        {
            Ray aimRay = CameraRigController.ModifyAimRayIfApplicable(GetAimRay(), gameObject, out _);
            // The blast comes out of his left hand for VFX and sound, but the
            // orb starts on the camera aim ray so it hits where the crosshair is.
            string originBone = "l_finger1";
            Transform leftHand = TerminusModelAnimator.FindChild(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindBone(characterBody, originBone);
            if (!leftHand)
                leftHand = TerminusModelAnimator.FindChild(characterBody, "Muzzle");
            Vector3 handOrigin = leftHand ? leftHand.position : aimRay.origin;
            Vector3 origin = aimRay.origin;
            Vector3 direction = aimRay.direction.sqrMagnitude > 0.0001f
                ? aimRay.direction.normalized : transform.forward;

            float coefficient = TerminusTuning.SupernovaDamageCoefficient +
                storedCharges * TerminusTuning.SupernovaDamagePerCharge;
            if (decimation)
                coefficient *= TerminusTuning.SupernovaDecimationProjectileScale;
            int consecutiveShot = TerminusModelAnimator.NextConsecutiveShot(characterBody);

            TerminusEffects.SpawnShake(handOrigin, TerminusTuning.BlastShakeAmplitude, 0.1f, 25f);
            if (leftHand && TerminusEffects.MuzzleFlash)
                TerminusEffects.SpawnAttached(TerminusEffects.MuzzleFlash, leftHand,
                    Vector3.zero, Quaternion.identity);
            Networking.NetVfxSpawn.Send(characterBody, 1, consecutiveShot,
                Vector3.zero, Quaternion.identity, Vector3.one);
            TerminusSounds.PlayCalamityFire(characterBody, handOrigin, consecutiveShot);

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
                comboNumber = Projectiles.PackCombo(characterBody, raging, storedCharges, false)
            });
            Log.Debug("Abilities", $"Supernova orb charges={storedCharges} decimation={decimation} " +
                $"coefficient={coefficient:0.##} origin={origin} dir={direction} " +
                $"server={UnityEngine.Networking.NetworkServer.active} authority={isAuthority}");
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
