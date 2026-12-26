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

        public bool IsDismissal
        {
            get { return started && stopping; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            started = false;
            finished = false;
            endingBurstPlayed = false;
            meter = GetComponent<TerminusAbyssalEnergyMeter>();
            stopping = TerminusAbyssalEmpowering.IsEmpowered(characterBody);
            started = true;
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Special);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                stopping ? "HookedPull" : "Kneel", 0.18f);
            TerminusSounds.PlaySiphonActivate(characterBody,
                characterBody ? characterBody.corePosition : transform.position, true);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject, true);
            if (isAuthority && characterBody && !stopping)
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
            if (characterDirection)
                characterDirection.moveVector = Vector3.zero;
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
            return endingBurstPlayed ? "UltExplode" : "HookedPull";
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
            RotateTowardAim();
            if (siphonLoop && characterBody)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (finished)
                return;
            if (stopping && !endingBurstPlayed && fixedAge >= EndingBurstTime)
            {
                endingBurstPlayed = true;
                if (isAuthority)
                    TriggerDismissalExplosion();
                TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                    "UltExplode", 0.05f);
            }
            if (isAuthority && characterBody && !stopping)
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
            GameObject effect = TerminusEffects.AbyssalRitualAoeFor(characterBody);
            if (effect)
                TerminusEffects.Spawn(effect, characterBody.footPosition,
                    Quaternion.identity, 2.2f * sizeScale);
        }

        // The kneel holds position, but Terminus can still turn toward the
        // crosshair slowly so the channel does not feel frozen.
        void RotateTowardAim()
        {
            if (!characterDirection || !inputBank)
                return;
            Vector3 aim = inputBank.aimDirection;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.0001f)
                return;
            aim.Normalize();
            Vector3 current = characterDirection.forward;
            current.y = 0f;
            if (current.sqrMagnitude < 0.0001f)
                current = transform.forward;
            current.y = 0f;
            if (current.sqrMagnitude < 0.0001f)
                current = aim;
            current.Normalize();
            float maxDegrees = Mathf.Max(0f, TerminusTuning.AbyssalRitualTurnSpeed) *
                Time.fixedDeltaTime;
            Vector3 next = Vector3.RotateTowards(current, aim,
                maxDegrees * Mathf.Deg2Rad, 0f);
            characterDirection.moveVector = Vector3.zero;
            characterDirection.forward = next;
        }

        void TriggerDismissalExplosion()
        {
            if (!characterBody)
                return;
            Vector3 position = characterBody.corePosition;
            float durationScale = TerminusAbyssalEmpowering.ExplosionScaleFor(characterBody);
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float radius = TerminusTuning.AbyssalDismissalExplosionRadius *
                durationScale * sizeScale;
            GameObject effect = TerminusEffects.AbyssalDismissalExplosionFor(characterBody);
            TerminusEffects.Spawn(effect, position, Quaternion.identity,
                TerminusTuning.AbyssalDismissalExplosionEffectScale * durationScale * sizeScale);
            TerminusEffects.SpawnShake(position, 0.9f, 0.3f, 55f);
            TerminusSounds.PlayUltimateExplosion(characterBody, position);
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = characterBody.damage *
                    TerminusTuning.AbyssalDismissalExplosionDamageCoefficient * durationScale,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = 1f,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Special),
                crit = false
            }.Fire();
            Log.Debug("Abilities", $"Abyssal Dismissal explosion radius={radius:0.##} durationScale={durationScale:0.##} hits={result.hitCount}");
        }

        void FinishRitual()
        {
            // With 50%+ Abyssal Overcharge, spend the bar to strengthen this
            // empowered window. 100% gives the high tier.
            int tier = 0;
            if (!stopping && characterBody && meter && meter.MaxOvercharge > 0f)
            {
                float fraction = meter.Overcharge / meter.MaxOvercharge;
                if (fraction >= TerminusTuning.AbyssalRitualOverchargeHighFraction - 0.0001f)
                    tier = 2;
                else if (fraction >= TerminusTuning.AbyssalRitualOverchargeMinFraction - 0.0001f)
                    tier = 1;
            }
            // Server-authoritative buff and overcharge spend, persisted on the master.
            Networking.NetServerActions.SendAbyssalEmpowering(characterBody, !stopping, tier);
            Log.Debug("Abilities", $"Abyssal Ritual finish stopping={stopping} overchargeTier={tier}");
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
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.2f);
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
