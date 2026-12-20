using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Utility: hold Utility to kneel for up to UndyingOathMaxDuration.
    /// Kneeling roots Terminus, cuts damage taken, and blocks stuns and
    /// knockback. Each completed second knelt heals and grants a Calamity
    /// Charge on rising. Rising also sends a grounding pulse, or a damaging
    /// stun slam with Crush.
    /// </summary>
    public class UndyingOath : BaseSkillState
    {
        const float RiseRecoverDuration = 0.35f;

        float exitTime;
        bool rose;
        int ticksApplied;
        GameObject siphonLoop;
        TerminusOathChargeBar chargeBar;

        /// <summary>True while the kneel protection is active.</summary>
        public bool IsKneeling
        {
            get { return !rose; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Utility);
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostUtility);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Kneel", 0.1f);
            TerminusSounds.PlaySiphonActivate(characterBody,
                characterBody ? characterBody.corePosition : transform.position, true);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject, true);
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }
            exitTime = float.MaxValue;
            chargeBar = GetComponent<TerminusOathChargeBar>();
            if (chargeBar)
                chargeBar.SetCharge(0f, TerminusTuning.UndyingOathMaxDuration,
                    TerminusTuning.UndyingOathRewardInterval);
            Log.Debug("Abilities", $"Undying Oath kneel started max={TerminusTuning.UndyingOathMaxDuration:0.##}s");
        }

        public void RefreshAnimation()
        {
            TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                rose ? "Empty" : "Kneel", 0.1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (siphonLoop && characterBody && !rose)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (!rose && characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }

            if (!rose)
            {
                if (chargeBar)
                    chargeBar.SetCharge(fixedAge / Mathf.Max(0.05f, TerminusTuning.UndyingOathMaxDuration),
                        TerminusTuning.UndyingOathMaxDuration, TerminusTuning.UndyingOathRewardInterval);
                if (isAuthority)
                {
                    float interval = Mathf.Max(0.05f, TerminusTuning.UndyingOathRewardInterval);
                    int maxTicks = Mathf.Max(0, Mathf.FloorToInt(
                        TerminusTuning.UndyingOathMaxDuration / interval + 0.0001f));
                    int dueTicks = Mathf.Min(maxTicks,
                        Mathf.FloorToInt(Mathf.Min(fixedAge, TerminusTuning.UndyingOathMaxDuration) /
                            interval + 0.0001f));
                    while (ticksApplied < dueTicks)
                    {
                        ticksApplied++;
                        Networking.NetServerActions.SendOathTick(characterBody);
                    }
                }
                bool holding = IsKeyDownAuthority();
                bool canRelease = fixedAge >= TerminusTuning.UndyingOathMinDuration && !holding;
                bool maxed = fixedAge >= TerminusTuning.UndyingOathMaxDuration;
                if (!isAuthority)
                {
                    if (maxed)
                        BeginRise(TerminusTuning.UndyingOathMaxDuration);
                    return;
                }
                if (canRelease || maxed)
                {
                    float held = Mathf.Min(fixedAge, TerminusTuning.UndyingOathMaxDuration);
                    BeginRise(held);
                    Rise(held);
                }
            }

            if (isAuthority && rose && fixedAge >= exitTime)
                outer.SetNextStateToMain();
        }

        void BeginRise(float heldTime)
        {
            rose = true;
            exitTime = fixedAge + RiseRecoverDuration;
            if (chargeBar)
                chargeBar.Clear();
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.2f);
            TerminusSounds.PlaySiphonEnd(characterBody,
                characterBody ? characterBody.corePosition : transform.position, true);
        }

        void Rise(float heldTime)
        {
            bool crush = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Crush);
            Networking.NetServerActions.SendOathRise(characterBody, crush);

            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            Vector3 position = transform.position;
            float radius = (crush ? TerminusTuning.CrushRadius
                : TerminusTuning.UndyingOathPulseRadius) * sizeScale;
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            bool raging = rage && rage.RageBonus > 0f;

            if (crush)
            {
                TerminusEffects.Spawn(TerminusEffects.CrushSlam, position,
                    Quaternion.identity, sizeScale);
                TerminusEffects.Spawn(TerminusEffects.ShatterfallImpact, position,
                    Quaternion.identity, radius);
            }
            else
            {
                GameObject pulse = TerminusEffects.BlastExplosionFor(characterBody, raging);
                TerminusEffects.Spawn(pulse, position + Vector3.up * sizeScale,
                    Quaternion.identity, Mathf.Max(1f, radius /
                        (TerminusTuning.UndyingOathPulseRadius * TerminusSeethingRage.BaseSizeMultiplier)));
            }
            TerminusEffects.SpawnShake(position, 0.8f, 0.25f, 45f);
            Log.Debug("Abilities", $"Undying Oath rise held={heldTime:0.##}s ticks={ticksApplied} crush={crush} " +
                $"radius={radius:0.##} server={NetworkServer.active} authority={isAuthority}");
        }

        void InterruptOtherActions()
        {
            if (!isAuthority || !skillLocator)
                return;
            GenericSkill[] slots = { skillLocator.primary, skillLocator.secondary, skillLocator.special };
            for (int i = 0; i < slots.Length; i++)
            {
                GenericSkill skill = slots[i];
                if (!skill || !skill.skillDef)
                    continue;
                EntityStateMachine machine = EntityStateMachine.FindByCustomName(
                    gameObject, skill.skillDef.activationStateMachineName);
                if (machine && machine != outer)
                    machine.SetNextStateToMain();
            }
        }

        public override void OnExit()
        {
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
            if (chargeBar)
                chargeBar.Clear();
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Utility);
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
