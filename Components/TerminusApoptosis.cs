using EntityStates;
using R2API.Networking;
using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Reanimate: an Apoptosis bar that fills from kills, assists, and hits.
    /// At full, lethal damage makes Terminus collapse, erupt, and rise again.
    /// </summary>
    public class TerminusApoptosis : MonoBehaviour
    {
        public float apoptosis;

        // Saved on the CharacterMaster so a mid-stage body respawn cannot
        // reset the Reanimate revival penalty.
        public int triggersThisStage
        {
            get
            {
                TerminusPersistentState state = TerminusPersistentState.Find(
                    body ? body : GetComponent<CharacterBody>());
                return state ? state.reanimateTriggersThisStage : 0;
            }
            set
            {
                if (!NetworkServer.active)
                    return;
                TerminusPersistentState state = TerminusPersistentState.Ensure(
                    body ? body : GetComponent<CharacterBody>());
                if (state)
                    state.reanimateTriggersThisStage = Mathf.Max(0, value);
            }
        }

        CharacterBody body;
        HealthComponent healthComponent;
        CharacterMotor motor;
        TeamComponent teamComponent;

        bool collapsing;
        bool pendingReanimate;
        float pendingTimer;
        float ignoreGainUntil;
        float collapseTimer;
        float invulnerabilityTimer;
        int displayed = -1;

        // Client-only visual copy of the server's Reanimate timeline.
        bool clientSequenceActive;
        int clientPhase;
        float clientTimer;

        public bool IsReanimating
        {
            get { return pendingReanimate || collapsing || fading || clientSequenceActive; }
        }

        /// <summary>Starts the visual-only Reanimate sequence on a client.</summary>
        public void BeginClientReanimate()
        {
            if (NetworkServer.active || !body)
                return;
            clientSequenceActive = true;
            clientPhase = 0;
            clientTimer = TerminusTuning.ReanimateDelay;
            chargePlayed = false;
            InterruptSkills();
            if (motor)
                motor.velocity = Vector3.zero;
            TerminusModelAnimator.PlayDeath(body, true);
            body.MarkAllStatsDirty();
            Log.Debug("Passive", $"Client Reanimate sequence started ({clientTimer:0.##}s delay).");
        }

        void InterruptSkills()
        {
            string[] machines = { "Weapon", "Secondary", "Utility", "Special" };
            for (int i = 0; i < machines.Length; i++)
            {
                EntityStateMachine machine = EntityStateMachine.FindByCustomName(gameObject, machines[i]);
                if (!machine || (machine.IsInMainState() && !machine.HasPendingState()))
                    continue;
                // Apply the exit now instead of next FixedUpdate, so a skill's
                // OnExit cannot play a clip after PlayDeath has started.
                SerializableEntityStateType mainType = machine.mainStateType;
                machine.SetState(EntityStateCatalog.InstantiateState(ref mainType));
            }
            TerminusActionLock actionLock = GetComponent<TerminusActionLock>();
            if (actionLock)
                actionLock.CancelAll();
        }

        void UpdateClientReanimate(float dt)
        {
            if (!clientSequenceActive || !body)
                return;
            if (motor)
                motor.velocity = Vector3.zero;
            clientTimer -= dt;
            if (clientPhase == 0)
            {
                if (clientTimer > 0f)
                    return;
                clientPhase = 1;
                clientTimer = TerminusTuning.ReanimateFadeDuration;
                StartBury();
                return;
            }
            if (clientPhase == 1)
            {
                UpdateBury();
                if (clientTimer > 0f)
                    return;
                EndBury();
                clientPhase = 2;
                clientTimer = TerminusTuning.ReanimateAssembleDuration + TerminusTuning.ReanimateChargeDuration;
                chargePlayed = false;
                TerminusModelAnimator.Play(body, "FullBody, Override", "UltAssemble", 0.1f);
                TerminusSounds.PlayUltimateForming(body, body.corePosition);
                return;
            }
            if (clientPhase == 2)
            {
                if (!chargePlayed && clientTimer <= TerminusTuning.ReanimateChargeDuration)
                {
                    chargePlayed = true;
                    TerminusModelAnimator.Play(body, "FullBody, Override", "UltCharge", 0.1f);
                }
                if (clientTimer <= 0f)
                {
                    clientSequenceActive = false;
                    clientPhase = 0;
                    chargePlayed = false;
                    TerminusModelAnimator.Play(body, "FullBody, Override", "UltExplode", 0.05f);
                    TerminusModelAnimator.RestoreUpperLayers(body);
                    TerminusSounds.PlayUltimateExplosion(body, body.corePosition);
                    body.MarkAllStatsDirty();
                }
            }
        }

        bool fading;
        float fadeTimer;
        Transform buryModel;
        Vector3 buryStartPosition;

        void StartBury()
        {
            buryModel = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (buryModel)
                buryStartPosition = buryModel.localPosition;
        }

        void UpdateBury()
        {
            if (!buryModel)
                return;
            float progress = 1f - Mathf.Clamp01(fadeTimer / Mathf.Max(0.01f, TerminusTuning.ReanimateFadeDuration));
            buryModel.localPosition = buryStartPosition +
                Vector3.down * (TerminusTuning.ReanimateBuryDepth * progress);
        }

        void EndBury()
        {
            if (buryModel)
                buryModel.localPosition = buryStartPosition;
            buryModel = null;
        }
        Renderer[] modelRenderers;
        bool[] modelRendererStates;

        void SetModelVisible(bool visible)
        {
            Transform model = body && body.modelLocator ? body.modelLocator.modelTransform : null;
            if (!model)
                return;
            if (!visible)
            {
                modelRenderers = model.GetComponentsInChildren<Renderer>(true);
                modelRendererStates = new bool[modelRenderers.Length];
                for (int i = 0; i < modelRenderers.Length; i++)
                {
                    modelRendererStates[i] = modelRenderers[i].enabled;
                    modelRenderers[i].enabled = false;
                }
            }
            else if (modelRenderers != null)
            {
                for (int i = 0; i < modelRenderers.Length; i++)
                {
                    if (modelRenderers[i])
                        modelRenderers[i].enabled = modelRendererStates[i];
                }
                modelRenderers = null;
                modelRendererStates = null;
            }
        }

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            healthComponent = GetComponent<HealthComponent>();
            motor = GetComponent<CharacterMotor>();
            teamComponent = GetComponent<TeamComponent>();
        }

        void Start()
        {
            if (!NetworkServer.active || !body)
                return;
            // Restore Apoptosis saved on the master by the previous body.
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (!state)
                return;
            apoptosis = Mathf.Clamp(state.apoptosis, 0f, MaxApoptosis);
            displayed = -1;
            SyncBuff();
            body.MarkAllStatsDirty();
            Networking.NetPersistentSnapshot.Send(body);
        }

        /// <summary>Applies the server's saved bar to a freshly spawned client body.</summary>
        public void ApplyClientSnapshot(float value)
        {
            if (NetworkServer.active)
                return;
            apoptosis = Mathf.Clamp(value, 0f, MaxApoptosis);
            displayed = -1;
            if (body)
                body.MarkAllStatsDirty();
        }

        void SaveState()
        {
            if (!NetworkServer.active)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state)
                state.apoptosis = Mathf.Clamp(apoptosis, 0f, MaxApoptosis);
        }

        void Update()
        {
            // Clients mirror Apoptosis from the networked buff stack so size,
            // ability areas and VFX scaling stay in sync on every machine.
            if (NetworkServer.active || !body || TerminusBuffs.Apoptosis == null)
                return;
            int stacks = body.GetBuffCount(TerminusBuffs.Apoptosis.buffIndex);
            if (stacks >= 0)
                apoptosis = stacks;
        }

        public void ResetForStage()
        {
            if (NetworkServer.active)
                triggersThisStage = 0;
        }

        /// <summary>Stops a client-only Reanimate timeline if the body truly dies.</summary>
        public void CancelClientReanimate()
        {
            if (NetworkServer.active)
                return;
            if (clientSequenceActive || buryModel)
            {
                clientSequenceActive = false;
                clientPhase = 0;
                chargePlayed = false;
                EndBury();
                Log.Debug("Passive", "Client Reanimate sequence cancelled by death.");
            }
        }

        public float MaxApoptosis
        {
            get { return 100f; }
        }

        public void AddHit(float amount)
        {
            if (!NetworkServer.active || amount <= 0f || Time.time < ignoreGainUntil)
                return;
            // Same level falloff as kills, so late-game hits do not snowball.
            amount /= 1f + TerminusTuning.ApoptosisLevelGainFalloff * Mathf.Max(0f, body.level - 1f);
            amount *= TerminusTuning.ApoptosisGainMultiplier;
            apoptosis = Mathf.Min(MaxApoptosis, apoptosis + amount);
            Log.Debug("Passive", $"Apoptosis {apoptosis:0.#} (+{amount:0.###} from hit)");
            SaveState();
            SyncBuff();
        }

        /// <summary>Hit-based gain for every talent. Seething Rage doubles it by default.</summary>
        public static void AddFromHit(CharacterBody attacker, float amount,
            bool applySeethingMultiplier = true)
        {
            if (!attacker || amount <= 0f)
                return;
            TerminusApoptosis apoptosisComponent = attacker.GetComponent<TerminusApoptosis>();
            if (!apoptosisComponent)
                return;
            if (applySeethingMultiplier &&
                TerminusTalent.Has(attacker, TerminusTalent.Talent.SeethingRage))
                amount *= TerminusTuning.SeethingRageHitGainMultiplier;
            apoptosisComponent.AddHit(amount);
        }


        public void AddFromKill(CharacterBody victim)
        {
            if (!NetworkServer.active || !victim || Time.time < ignoreGainUntil)
                return;
            float baseGain = TerminusTuning.ApoptosisKillGain;
            if (victim.isBoss)
                baseGain *= TerminusTuning.ApoptosisBossKillMultiplier;
            else if (victim.isElite)
                baseGain *= TerminusTuning.ApoptosisEliteKillMultiplier;
            // Each revival this stage makes the next one harder to charge.
            float gain = baseGain / (1 + triggersThisStage);
            // Higher levels make the passive harder to obtain.
            gain /= 1f + TerminusTuning.ApoptosisLevelGainFalloff * Mathf.Max(0f, body.level - 1f);
            gain *= TerminusTuning.ApoptosisGainMultiplier;
            apoptosis = Mathf.Min(MaxApoptosis, apoptosis + gain);
            Log.Debug("Passive", $"Apoptosis {apoptosis:0.#} (+{gain:0.#} of {baseGain:0.#}) from {victim.name}");
            SaveState();
            SyncBuff();
            if (TerminusBuffs.Apoptosis != null && body)
                body.MarkAllStatsDirty();
        }

        /// <summary>Returns true when the incoming damage was consumed.</summary>
        public bool TryInterceptLethal(DamageInfo damageInfo, HealthComponent self)
        {
            if (!NetworkServer.active || damageInfo == null || !self || damageInfo.rejected)
                return false;
            bool voidDeath = (damageInfo.damageType.damageType & DamageType.VoidDeath) != 0 &&
                (!body || (body.bodyFlags & CharacterBody.BodyFlags.ImmuneToVoidDeath) == 0);
            if (damageInfo.damage <= 0f && !voidDeath)
                return false;

            if (invulnerabilityTimer > 0f || collapsing || pendingReanimate || fading)
            {
                damageInfo.damage = 0f;
                damageInfo.rejected = true;
                ClearInstantKillFlags(damageInfo);
                return true;
            }

            float pool = self.health + self.shield + self.barrier;
            if (!voidDeath && damageInfo.damage < pool)
                return false;
            if (apoptosis < 100f)
                return false;

            triggersThisStage++;
            SyncBuff();
            damageInfo.damage = 0f;
            // VoidDeath kills in TakeDamageProcess even when damage is zero.
            // Reject the hit and strip the instant-kill flags too.
            damageInfo.rejected = true;
            ClearInstantKillFlags(damageInfo);
            // Short delay before the collapse, so it does not snap on instantly.
            pendingReanimate = true;
            pendingTimer = TerminusTuning.ReanimateDelay;
            chargePlayed = false;
            // Stop active skills before the collapse, so no leap, shot, or
            // upper-body clip can keep running or override the Reanimate clips.
            InterruptSkills();
            // Play the death animation during the delay, then the reanimate sequence.
            TerminusModelAnimator.PlayDeath(body, true);
            // Clients run a visual-only copy of the same timeline, and root
            // themselves while it plays.
            if (body)
                Networking.NetVfxSpawn.Send(body, 3, 0, Vector3.zero,
                    Quaternion.identity, Vector3.one);
            Log.Debug("Passive", $"Reanimate armed for {pendingTimer:0.##}s.");
            return true;
        }

        static void ClearInstantKillFlags(DamageInfo damageInfo)
        {
            DamageTypeCombo dtype = damageInfo.damageType;
            dtype.damageType &= ~DamageType.VoidDeath;
            dtype.damageTypeExtended &= ~(DamageTypeExtended.ExecuteLowHealth |
                DamageTypeExtended.Suffocate | DamageTypeExtended.Recycled);
            damageInfo.damageType = dtype;
        }

        void StartCollapse()
        {
            collapsing = true;
            collapseTimer = TerminusTuning.ReanimateAssembleDuration + TerminusTuning.ReanimateChargeDuration;
            if (motor)
                motor.velocity = Vector3.zero;
            TerminusModelAnimator.Play(body, "FullBody, Override", "UltAssemble", 0.1f);
            TerminusSounds.PlayUltimateForming(body, body ? body.corePosition : transform.position);
            Log.Message("Reanimate: collapsing.");
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (!NetworkServer.active)
            {
                UpdateClientReanimate(dt);
                if (clientSequenceActive && motor)
                    motor.velocity = Vector3.zero;
                return;
            }
            if (invulnerabilityTimer > 0f)
                invulnerabilityTimer -= dt;

            if (pendingReanimate)
            {
                if (motor)
                    motor.velocity = Vector3.zero;
                pendingTimer -= dt;
                if (pendingTimer <= 0f)
                {
                    pendingReanimate = false;
                    // Sink into the ground, then the assemble sequence rises him.
                    fading = true;
                    fadeTimer = TerminusTuning.ReanimateFadeDuration;
                    StartBury();
                }
                return;
            }

            if (fading)
            {
                if (motor)
                    motor.velocity = Vector3.zero;
                fadeTimer -= dt;
                UpdateBury();
                if (fadeTimer <= 0f)
                {
                    fading = false;
                    EndBury();
                    StartCollapse();
                }
                return;
            }

            if (!collapsing)
                return;

            collapseTimer -= dt;
            if (motor)
                motor.velocity = Vector3.zero;

            if (!chargePlayed && collapseTimer <= TerminusTuning.ReanimateChargeDuration)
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
            TerminusModelAnimator.RestoreUpperLayers(body);
            TerminusSounds.PlayUltimateExplosion(body, position);
            TerminusSeethingRage rage = body ? body.GetComponent<TerminusSeethingRage>() : null;
            GameObject eruptionEffect = TerminusEffects.ApoptosisEruptionFor(body,
                rage && rage.RageBonus > 0f);
            TerminusEffects.Spawn(eruptionEffect, position, Quaternion.identity, 1.5f);

            float damage = body
                ? body.damage * TerminusTuning.EruptionDamageCoefficient
                : 100f;
            float radius = TerminusTuning.EruptionRadius;
            Log.Debug("Passive", $"Eruption damage={damage:0.#} radius={radius:0.##}");

            BlastAttack.Result eruptionResult = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = 1f,
                teamIndex = teamComponent ? teamComponent.teamIndex : TeamIndex.Player,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Special),
                crit = false
            }.Fire();

            if (healthComponent)
                TerminusHealth.HealToFraction(healthComponent, TerminusTuning.EruptionHealFraction);
            TerminusAbyssalEnergyMeter.RefundHitEnergy(body, eruptionResult.hitCount);

            invulnerabilityTimer = TerminusTuning.EruptionInvulnerability;
            // Reset the bar only now, so he keeps his size through the collapse.
            apoptosis = 0f;
            SaveState();
            SyncBuff();
            // With Seething Rage, the eruption's own hits seed the new bar at a
            // lower rate. Do this before the post-eruption lock starts; the lock
            // still blocks kills and other procs for its full duration.
            if (eruptionResult.hitCount > 0 && TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
            {
                float previousIgnore = ignoreGainUntil;
                ignoreGainUntil = float.NegativeInfinity;
                // Keep the eruption seed flat; do not apply the Seething hit
                // multiplier a second time on top of EruptionApoptosisGainPerHit.
                AddFromHit(body, TerminusTuning.EruptionApoptosisGainPerHit * eruptionResult.hitCount,
                    false);
                ignoreGainUntil = previousIgnore;
            }
            ignoreGainUntil = Time.time + TerminusTuning.PostEruptionGainIgnore;
            GetComponent<TerminusAbyssalEnergyMeter>()?.RefillFull();
            GetComponent<TerminusAbyssalEmpowering>()?.StartTemporary(
                TerminusTuning.AbyssalEmpoweringReanimateDuration);
            Log.Message("Reanimate: eruption.");
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Apoptosis == null)
                return;
            // One buff stack per percent, so a kill shows its exact gain (3/10/35).
            int count = Mathf.Clamp(Mathf.FloorToInt(apoptosis), 0, Mathf.FloorToInt(MaxApoptosis));
            if (count == displayed)
                return;
            displayed = count;
            body.SetBuffCount(TerminusBuffs.Apoptosis.buffIndex, count);
        }
    }
}
