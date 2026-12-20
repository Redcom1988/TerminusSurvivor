using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Utility: kneel in place, endure attacks, then rise with a
    /// heal, a Calamity Charge, and a grounding pulse. With Crush the rise
    /// becomes a damaging slam that stuns and sends shockwaves.
    /// </summary>
    public class UndyingOath : BaseSkillState
    {
        const float RiseRecoverDuration = 0.35f;

        float riseTime;
        float exitTime;
        bool rose;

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
                characterBody ? characterBody.corePosition : transform.position);
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }
            riseTime = TerminusTuning.UndyingOathKneelDuration;
            exitTime = riseTime + RiseRecoverDuration;
            Log.Debug("Abilities", $"Undying Oath kneel duration={riseTime:0.##}");
        }

        public void RefreshAnimation()
        {
            TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                rose ? "Empty" : "Kneel", 0.1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!rose && characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }

            if (!rose && fixedAge >= riseTime)
            {
                rose = true;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.2f);
                TerminusSounds.PlaySiphonEnd(characterBody,
                    characterBody ? characterBody.corePosition : transform.position);
                if (isAuthority)
                    Rise();
            }

            if (isAuthority && rose && fixedAge >= exitTime)
                outer.SetNextStateToMain();
        }

        void Rise()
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
            TerminusSounds.PlayAxeImpact(characterBody, position);
            Networking.NetVfxSpawn.Send(characterBody, 4, 0, position,
                Quaternion.identity, Vector3.one);
            Log.Debug("Abilities", $"Undying Oath rise crush={crush} radius={radius:0.##} " +
                $"server={NetworkServer.active} authority={isAuthority}");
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
