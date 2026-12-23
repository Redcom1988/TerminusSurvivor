using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Special: Abyssal Ritual. Kneel for a fixed 2.5s channel.
    /// Can only be cancelled by death. At the end, starts Abyssal Empowering
    /// if none is active, or stops it if one is active.
    /// </summary>
    public class AbyssalRitual : BaseSkillState
    {
        bool stopping;
        bool finished;
        GameObject siphonLoop;
        GameObject ritualGround;
        TerminusAbyssalEnergyMeter meter;

        public bool IsChanneling
        {
            get { return !finished; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            meter = GetComponent<TerminusAbyssalEnergyMeter>();
            stopping = TerminusAbyssalEmpowering.IsEmpowered(characterBody);
            if (!stopping && meter && meter.meter < meter.MaxMeter - 0.01f)
            {
                if (isAuthority || NetworkServer.active)
                    outer.SetNextStateToMain();
                return;
            }
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Special);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Kneel", 0.1f);
            TerminusSounds.PlaySiphonActivate(characterBody,
                characterBody ? characterBody.corePosition : transform.position, true);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject, true);
            if (isAuthority && TerminusEffects.AbyssalRitualGround && characterBody)
            {
                float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
                ritualGround = TerminusEffects.SpawnAt(TerminusEffects.AbyssalRitualGround,
                    characterBody.footPosition, Quaternion.identity,
                    Vector3.one * (2.5f * sizeScale));
            }
            if (characterBody)
                characterBody.isSprinting = false;
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }
            Log.Debug("Abilities", $"Abyssal Ritual start stopping={stopping} " +
                $"energy={(meter ? meter.meter : 0f):0.#}");
        }

        public void RefreshAnimation()
        {
            TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                finished ? "Empty" : "Kneel", 0.1f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (characterBody)
                characterBody.isSprinting = false;
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }
            if (siphonLoop && characterBody)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (finished)
                return;
            if (fixedAge >= TerminusTuning.AbyssalRitualDuration)
            {
                finished = true;
                if (isAuthority)
                    FinishRitual();
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.15f);
                outer.SetNextStateToMain();
            }
        }

        void FinishRitual()
        {
            // Server-authoritative buff, persisted on the master.
            Networking.NetServerActions.SendAbyssalEmpowering(characterBody, !stopping);
        }

        void InterruptOtherActions()
        {
            if (!isAuthority || !skillLocator)
                return;
            GenericSkill[] slots = { skillLocator.primary, skillLocator.secondary, skillLocator.utility };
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
            if (ritualGround)
                Destroy(ritualGround);
            ritualGround = null;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Special);
            TerminusSounds.PlaySiphonEnd(characterBody,
                characterBody ? characterBody.corePosition : transform.position, true);
            base.OnExit();
        }

        // Only death may interrupt the ritual.
        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Death;
        }
    }
}
