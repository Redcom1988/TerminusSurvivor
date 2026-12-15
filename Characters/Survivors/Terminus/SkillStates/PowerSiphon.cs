using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Special: raises the Siphon funnel while the button is held.
    /// The meter itself lives on TerminusSiphonMeter.
    /// </summary>
    public class PowerSiphon : BaseSkillState
    {
        TerminusSiphonMeter meter;
        bool raised;
        GameObject siphonLoop;
        GameObject siphonVfx;

        void SpawnSiphonVfx(float scale)
        {
            // One funnel at a time: overlapping instances read as one huge effect.
            if (siphonVfx)
                Destroy(siphonVfx);
            TerminusSiphonAnchor siphonAnchor = GetComponent<TerminusSiphonAnchor>();
            Transform parent = siphonAnchor ? siphonAnchor.Anchor : null;
            if (!parent)
            {
                Transform hand = TerminusModelAnimator.FindBone(characterBody, "l_hand");
                parent = hand;
            }
            if (!parent && characterBody && characterBody.modelLocator)
                parent = characterBody.modelLocator.modelTransform;
            if (!parent)
                return;
            // The effect does not scale with the model, so scale it by his size,
            // normalized so the max-size look stays the same.
            float sizeMultiplier = TerminusSeethingRage.ScaleFactor(characterBody) /
                (1f + TerminusTuning.SeethingRageScalePerPercent) *
                TerminusTuning.SiphonVfxScaleMultiplier;
            // Held in his left hand, so it follows the hand and stays small.
            siphonVfx = TerminusEffects.SpawnAttached(TerminusEffects.SiphonEffectFor(characterBody),
                parent, Vector3.zero, Quaternion.identity, scale * sizeMultiplier);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            meter = GetComponent<TerminusSiphonMeter>();
            if (meter && !meter.CanActivate)
            {
                outer.SetNextStateToMain();
                return;
            }

            raised = true;
            TerminusActionLock.TryCancelPrimary(gameObject);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Special);
            if (meter)
                meter.SetActive(true);
            GenericSkill specialSkill = characterBody && characterBody.skillLocator ? characterBody.skillLocator.special : null;
            Log.Debug("Abilities", $"Siphon raised, meter={meter.meter:0.#} max={meter.MaxMeter:0.#} recharge={meter.RechargeMultiplier:0.##}x " +
                $"specialStock={(specialSkill ? specialSkill.stock : 0)}/{ (specialSkill ? specialSkill.maxStock : 0)} " +
                $"bonusStock={(specialSkill ? specialSkill.bonusStockFromBody : 0)} " +
                $"baseMaxStock={(specialSkill && specialSkill.skillDef ? specialSkill.skillDef.baseMaxStock : 0)}");
            TerminusModelAnimator.SetBool(characterBody, "Siphoning", true);
            TerminusModelAnimator.Play(characterBody, "Special", "QIntro", 0.05f);
            TerminusSounds.PlaySiphonActivate(characterBody ? characterBody.corePosition : transform.position);
            SpawnSiphonVfx(0.35f);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject);
        }

        bool idleStarted;
        const float IntroDuration = 0.13f;
        float vfxTimer;

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!isAuthority)
                return;
            if (!idleStarted && fixedAge >= IntroDuration)
            {
                idleStarted = true;
                TerminusModelAnimator.Play(characterBody, "Special", "QIdle", 0.1f);
            }

            // Keep a visible funnel up only while the Siphon is actually active.
            vfxTimer -= Time.fixedDeltaTime;
            if (vfxTimer <= 0f && meter && meter.active)
            {
                vfxTimer = 0.25f;
                SpawnSiphonVfx(0.3f);
            }

            bool held = inputBank && inputBank.skill4.down;
            // Cannot drop the funnel during the first half second.
            if (fixedAge < MinHoldDuration)
                held = true;
            if (!meter || !meter.active || !held)
                outer.SetNextStateToMain();
        }

        const float MinHoldDuration = 0.5f;

        public override void OnExit()
        {
            base.OnExit();
            if (siphonVfx)
            {
                Destroy(siphonVfx);
                siphonVfx = null;
            }
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Special);
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
            if (raised)
            {
                if (meter)
                    meter.SetActive(false);
                TerminusModelAnimator.SetBool(characterBody, "Siphoning", false);
                TerminusModelAnimator.Play(characterBody, "Special", "QOutro", 0.05f);
                TerminusSounds.PlaySiphonEnd(characterBody ? characterBody.corePosition : transform.position);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }
    }
}
