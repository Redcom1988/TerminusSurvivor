using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Reanimate: a Apoptosis bar that fills from kills. At full, lethal
    /// damage makes Terminus collapse, erupt, and rise again.
    /// </summary>
    public class TerminusApoptosis : MonoBehaviour
    {
        public float apoptosis;
        public int triggersThisStage;

        CharacterBody body;
        HealthComponent healthComponent;
        CharacterMotor motor;
        TeamComponent teamComponent;

        bool collapsing;
        bool pendingReanimate;
        float pendingTimer;
        float collapseTimer;
        float invulnerabilityTimer;
        int displayed = -1;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            healthComponent = GetComponent<HealthComponent>();
            motor = GetComponent<CharacterMotor>();
            teamComponent = GetComponent<TeamComponent>();
        }

        public void ResetForStage()
        {
            triggersThisStage = 0;
        }

        public void AddFromKill(CharacterBody victim)
        {
            if (!NetworkServer.active || !victim)
                return;
            float baseGain = victim.isBoss ? TerminusTuning.ApoptosisPerBossKill
                : (victim.isElite ? TerminusTuning.ApoptosisPerEliteKill : TerminusTuning.ApoptosisPerNormalKill);
            // Each revival this stage makes the next one harder to charge.
            float gain = baseGain / (1 + triggersThisStage);
            apoptosis = Mathf.Min(100f, apoptosis + gain);
            Log.Debug("Passive", $"Apoptosis {apoptosis:0.#} (+{gain:0.#} of {baseGain:0.#}) from {victim.name}");
            SyncBuff();
        }

        /// <summary>Returns true when the incoming damage was consumed.</summary>
        public bool TryInterceptLethal(DamageInfo damageInfo, HealthComponent self)
        {
            if (!NetworkServer.active || damageInfo == null || damageInfo.damage <= 0f || !self)
                return false;

            if (invulnerabilityTimer > 0f || collapsing || pendingReanimate)
            {
                damageInfo.damage = 0f;
                return true;
            }

            float pool = self.health + self.shield + self.barrier;
            if (damageInfo.damage < pool)
                return false;
            if (apoptosis < 100f)
                return false;

            triggersThisStage++;
            apoptosis = 0f;
            SyncBuff();
            damageInfo.damage = 0f;
            // Short delay before the collapse, so it does not snap on instantly.
            pendingReanimate = true;
            pendingTimer = TerminusTuning.ReanimateDelay;
            Log.Debug("Passive", $"Reanimate armed for {pendingTimer:0.##}s.");
            return true;
        }

        void StartCollapse()
        {
            collapsing = true;
            collapseTimer = TerminusTuning.CollapseDuration;
            if (motor)
                motor.velocity = Vector3.zero;
            TerminusModelAnimator.Play(body, "FullBody, Override", "UltAssemble", 0.1f);
            TerminusSounds.PlayUltimateForming(body ? body.corePosition : transform.position);
            Log.Message("Reanimate: collapsing.");
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (invulnerabilityTimer > 0f)
                invulnerabilityTimer -= dt;

            if (pendingReanimate)
            {
                pendingTimer -= dt;
                if (pendingTimer <= 0f)
                {
                    pendingReanimate = false;
                    StartCollapse();
                }
                return;
            }

            if (!collapsing)
                return;

            collapseTimer -= dt;
            if (motor)
                motor.velocity = Vector3.zero;

            if (!chargePlayed && collapseTimer <= TerminusTuning.CollapseDuration * 0.5f)
            {
                chargePlayed = true;
                TerminusModelAnimator.Play(body, "FullBody, Override", "UltCharge", 0.1f);
            }

            if (collapseTimer <= 0f)
                Erupt();
        }

        bool chargePlayed;

        void Erupt()
        {
            collapsing = false;
            Vector3 position = body ? body.corePosition : transform.position;
            TerminusModelAnimator.Play(body, "FullBody, Override", "UltExplode", 0.05f);
            TerminusSounds.PlayUltimateExplosion(position);
            TerminusEffects.Spawn(TerminusEffects.ApoptosisEruption, position, Quaternion.identity, 1.5f);

            new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = body ? body.damage * TerminusTuning.EruptionDamageCoefficient : 100f,
                baseForce = 0f,
                radius = TerminusTuning.EruptionRadius,
                position = position,
                procCoefficient = 1f,
                teamIndex = teamComponent ? teamComponent.teamIndex : TeamIndex.Player,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Special),
                crit = false
            }.Fire();

            if (healthComponent)
            {
                float target = healthComponent.fullHealth * TerminusTuning.EruptionHealFraction;
                float missing = target - healthComponent.health;
                if (missing > 0f)
                    healthComponent.Heal(missing, default, false);
            }

            invulnerabilityTimer = TerminusTuning.EruptionInvulnerability;
            GetComponent<TerminusSiphonMeter>()?.RefillFull();
            Log.Message("Reanimate: eruption.");
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Apoptosis == null)
                return;
            // One buff stack per percent, so a kill shows its exact gain (3/10/35).
            int count = Mathf.Clamp(Mathf.FloorToInt(apoptosis), 0, 100);
            if (count == displayed)
                return;
            displayed = count;
            body.SetBuffCount(TerminusBuffs.Apoptosis.buffIndex, count);
        }
    }
}
