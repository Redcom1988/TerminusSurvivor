using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Special: Abyssal Ritual. Channel for a fixed 2.5s.
    /// Can only be cancelled by death. At the end, starts Abyssal Empowering
    /// if none is active, or stops it if one is active.
    /// </summary>
    public class AbyssalRitual : BaseSkillState
    {
        bool started;
        bool stopping;
        bool finished;
        bool endingBurstPlayed;
        GameObject siphonLoop;
        float ritualPulseTimer;
        TerminusAbyssalEnergyMeter meter;

        const float EndingBurstTime = 1.8f;

        public bool IsChanneling
        {
            get { return started && !finished; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            started = false;
            finished = false;
            endingBurstPlayed = false;
            meter = GetComponent<TerminusAbyssalEnergyMeter>();
            stopping = TerminusAbyssalEmpowering.IsEmpowered(characterBody);
            if (!stopping && meter && meter.meter < meter.MaxMeter - 0.01f)
            {
                Log.Debug("Abilities", $"Abyssal Ritual rejected energy={(meter ? meter.meter : 0f):0.#}");
                finished = true;
                if (isAuthority || NetworkServer.active)
                    outer.SetNextStateToMain();
                return;
            }
            started = true;
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Special);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                stopping ? "UltAssemble" : "Kneel", 0.1f);
            TerminusSounds.PlaySiphonActivate(characterBody,
                characterBody ? characterBody.corePosition : transform.position, true);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject, true);
            if (isAuthority && characterBody)
            {
                SpawnRitualAoe();
                ritualPulseTimer = TerminusTuning.AbyssalRitualPulseInterval;
            }
            if (characterBody)
                characterBody.isSprinting = false;
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                // Casting while jumping must not add more upward motion.
                if (velocity.y > 0f)
                    velocity.y = 0f;
                characterMotor.velocity = velocity;
            }
            Log.Debug("Abilities", $"Abyssal Ritual start stopping={stopping} " +
                $"energy={(meter ? meter.meter : 0f):0.#}");
        }

        public void RefreshAnimation()
        {
            if (!started)
                return;
            TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                finished ? "Empty" : CurrentChannelClip(), 0.1f);
        }

        string CurrentChannelClip()
        {
            if (!stopping)
                return "Kneel";
            return endingBurstPlayed ? "UltExplode" : "UltAssemble";
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!started)
                return;
            if (characterBody)
                characterBody.isSprinting = false;
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                if (velocity.y > 0f)
                    velocity.y = 0f;
                characterMotor.velocity = velocity;
            }
            if (siphonLoop && characterBody)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (finished)
                return;
            if (stopping && !endingBurstPlayed && fixedAge >= EndingBurstTime)
            {
                endingBurstPlayed = true;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                    "UltExplode", 0.05f);
            }
            if (isAuthority && characterBody)
            {
                ritualPulseTimer -= Time.fixedDeltaTime;
                if (ritualPulseTimer <= 0f)
                {
                    SpawnRitualAoe();
                    ritualPulseTimer = TerminusTuning.AbyssalRitualPulseInterval;
                }
            }
            if (fixedAge >= TerminusTuning.AbyssalRitualDuration)
            {
                finished = true;
                if (isAuthority)
                    FinishRitual();
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.15f);
                outer.SetNextStateToMain();
            }
        }

        void SpawnRitualAoe()
        {
            if (!characterBody)
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float radius = TerminusTuning.AbyssalRitualPulseRadius * sizeScale;
            Vector3 foot = characterBody.footPosition;
            if (TerminusEffects.AbyssalRitualAoe)
                TerminusEffects.Spawn(TerminusEffects.AbyssalRitualAoe, foot,
                    Quaternion.identity, radius);
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * TerminusTuning.AbyssalRitualPulseDamageCoefficient,
                baseForce = 0f,
                radius = radius,
                position = foot,
                procCoefficient = TerminusTuning.AbyssalRitualPulseProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Special),
                crit = false
            }.Fire();
            Log.Debug("Abilities", $"Abyssal Ritual pulse radius={radius:0.##} hits={result.hitCount} stopping={stopping}");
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
            if (started)
            {
                if (!finished)
                    Log.Debug("Abilities", $"Abyssal Ritual interrupted age={fixedAge:0.##} alive={(characterBody && characterBody.healthComponent ? characterBody.healthComponent.alive : false)}");
                TerminusSounds.StopSiphonLoop(siphonLoop);
                siphonLoop = null;
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
                GetComponent<TerminusActionLock>()?.End(SkillSlot.Special);
                TerminusSounds.PlaySiphonEnd(characterBody,
                    characterBody ? characterBody.corePosition : transform.position, true);
            }
            started = false;
            base.OnExit();
        }

        // Only death may interrupt the ritual.
        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Death;
        }
    }
}
