using RoR2;
using RoR2.Skills;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Abyssal Empowering state, kept on the master so it survives stage body
    /// respawns. A ritual starts it at full Abyssal Energy and another ritual
    /// stops it. While active, Terminus cannot heal from his own abilities.
    /// </summary>
    public class TerminusAbyssalEmpowering : MonoBehaviour
    {
        // Read by SubSkillsDisplay to list the transformed skills in its
        // character-select Extra Skills tab and pause-menu Abilities panel.
        public SkillDef[] primarySkillOverrides;
        public SkillDef[] secondarySkillOverrides;
        public SkillDef[] utilitySkillOverrides;
        public SkillDef[] specialSkillOverrides;

        CharacterBody body;
        float auraTimer;
        bool lastEmpowered;
        bool temporaryActive;
        bool overchargeActive;
        float ritualLingerRemaining;
        float temporaryRemaining;
        float empoweredDuration;

        /// <summary>Fading post-kneel protection left after Abyssal Ritual completes.</summary>
        public float RitualLingerRemaining
        {
            get { return ritualLingerRemaining; }
        }

        public void StartRitualLinger(float duration)
        {
            if (!NetworkServer.active)
                return;
            ritualLingerRemaining = Mathf.Max(ritualLingerRemaining, Mathf.Max(0f, duration));
        }

        /// <summary>Pushes enemies around Terminus away when Abyssal Ritual finishes.</summary>
        public static void RitualRisePush(CharacterBody body)
        {
            if (!NetworkServer.active || !body)
                return;
            float radius = TerminusTuning.AbyssalRitualRisePushRadius *
                TerminusSeethingRage.RangeScaleFactor(body);
            Vector3 origin = body.corePosition;
            TeamIndex team = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player;
            Collider[] hits = Physics.OverlapSphere(origin, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            int pushed = 0;
            for (int i = 0; i < hits.Length; i++)
            {
                HurtBox hurtBox = hits[i] ? hits[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == body.healthComponent ||
                    seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                CharacterMotor motor = health.body.characterMotor;
                if (!motor)
                    continue;
                Vector3 push = health.body.corePosition - origin;
                push.y = 0f;
                if (push.sqrMagnitude < 0.01f)
                    push = body.gameObject.transform.forward;
                push.y = 0f;
                push = push.sqrMagnitude > 0.0001f ? push.normalized : Vector3.forward;
                Vector3 force = push * TerminusTuning.AbyssalRitualRisePushForce +
                    Vector3.up * TerminusTuning.AbyssalRitualRisePushUpForce;
                motor.ApplyForce(force, true, false);
                pushed++;
            }
            Log.Debug("Abilities", $"Abyssal Ritual rise push radius={radius:0.##} pushed={pushed}");
        }

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        // Local visual aura and skill-transform display on every machine.
        // The buff itself is networked.
        void Update()
        {
            bool empowered = body && IsEmpowered(body);
            if (empowered != lastEmpowered)
            {
                lastEmpowered = empowered;
                TerminusSkillTransforms.SetEmpowered(body, empowered);
            }
            GameObject aura = empowered ? TerminusEffects.AbyssalAuraFor(body) : null;
            if (!aura)
                return;
            auraTimer -= Time.deltaTime;
            if (auraTimer > 0f)
                return;
            auraTimer = 0.9f;
            Transform parent = body.modelLocator && body.modelLocator.modelTransform
                ? body.modelLocator.modelTransform : body.gameObject.transform;
            if (!parent)
                return;
            float scale = Mathf.Max(1f, body.currentScale) * 0.55f;
            GameObject layer = TerminusEffects.SpawnAttached(aura,
                parent, Vector3.zero, Quaternion.identity, scale);
            if (layer)
                Destroy(layer, 1.6f);
        }

        void OnDestroy()
        {
            if (lastEmpowered)
                TerminusSkillTransforms.SetEmpowered(body, false);
        }

        void Start()
        {
            if (!NetworkServer.active || !body || !TerminusBuffs.AbyssalEmpowering)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state && state.abyssalEmpowering)
            {
                body.AddBuff(TerminusBuffs.AbyssalEmpowering);
                SetRitualOverchargePercent(body, state.abyssalRitualOverchargePercent);
            }
        }

        /// <summary>True when Abyssal Ritual is the chosen Special (base skill, even while transformed).</summary>
        public static bool IsAbyssalRitualEquipped(CharacterBody target)
        {
            GenericSkill special = target && target.skillLocator ? target.skillLocator.special : null;
            SkillDef def = special ? (special.baseSkill ? special.baseSkill : special.skillDef) : null;
            return def && def.skillNameToken ==
                Survivors.Terminus.TerminusSurvivor.TokenPrefix + "RITUAL_NAME";
        }

        /// <summary>Percent of Abyssal Overcharge spent by the ritual (0 or 25-100).</summary>
        public static int RitualOverchargePercent(CharacterBody target)
        {
            if (!target || !TerminusBuffs.RitualOvercharge)
                return 0;
            return Mathf.Clamp(target.GetBuffCount(TerminusBuffs.RitualOvercharge.buffIndex), 0, 100);
        }

        public static void SetRitualOverchargePercent(CharacterBody target, int percent)
        {
            if (!target)
                return;
            percent = Mathf.Clamp(percent, 0, 100);
            TerminusPersistentState state = TerminusPersistentState.Ensure(target);
            if (state)
                state.abyssalRitualOverchargePercent = percent;
            if (NetworkServer.active && TerminusBuffs.RitualOvercharge)
                target.SetBuffCount(TerminusBuffs.RitualOvercharge.buffIndex, percent);
            target.MarkAllStatsDirty();
        }

        /// <summary>-1 below the 25% threshold, then linear 0..1 up to 100%.</summary>
        static float RitualOverchargeScale(CharacterBody target)
        {
            int percent = RitualOverchargePercent(target);
            float minPercent = Mathf.Round(TerminusTuning.AbyssalRitualOverchargeMinFraction * 100f);
            if (percent <= 0 || percent < minPercent)
                return -1f;
            return Mathf.Clamp01((percent - minPercent) /
                Mathf.Max(1f, 100f - minPercent));
        }

        public static float RitualDamageBonus(CharacterBody target)
        {
            float t = RitualOverchargeScale(target);
            if (t < 0f)
                return 0f;
            return Mathf.Lerp(TerminusTuning.AbyssalRitualOverchargeMinDamageBonus,
                TerminusTuning.AbyssalRitualOverchargeMaxDamageBonus, t);
        }

        public static float RitualDamageMultiplier(CharacterBody target)
        {
            return 1f + RitualDamageBonus(target);
        }

        public static float RitualMoveSpeedBonus(CharacterBody target)
        {
            float t = RitualOverchargeScale(target);
            if (t < 0f)
                return 0f;
            return Mathf.Lerp(TerminusTuning.AbyssalRitualOverchargeMinMoveSpeedBonus,
                TerminusTuning.AbyssalRitualOverchargeMaxMoveSpeedBonus, t);
        }

        /// <summary>Multiplier for Abyssal Energy drain while empowered. 1 = normal.</summary>
        public static float RitualEnergyDrainMultiplier(CharacterBody target)
        {
            float t = RitualOverchargeScale(target);
            if (t < 0f)
                return 1f;
            float reduction = Mathf.Clamp01(TerminusTuning.AbyssalRitualOverchargeMaxDrainReduction) * t;
            return 1f - reduction;
        }

        public static bool IsEmpowered(CharacterBody target)
        {
            return target && TerminusBuffs.AbyssalEmpowering &&
                target.HasBuff(TerminusBuffs.AbyssalEmpowering);
        }

        public static void SetEmpowered(CharacterBody target, bool value, bool persist = true)
        {
            if (!NetworkServer.active || !target || !TerminusBuffs.AbyssalEmpowering)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(target);
            if (state)
            {
                if (persist)
                    state.abyssalEmpowering = value;
                if (!value)
                    state.abyssalRitualOverchargePercent = 0;
            }
            if (value)
                target.AddBuff(TerminusBuffs.AbyssalEmpowering);
            else
            {
                target.RemoveBuff(TerminusBuffs.AbyssalEmpowering);
                if (NetworkServer.active && TerminusBuffs.RitualOvercharge)
                    target.SetBuffCount(TerminusBuffs.RitualOvercharge.buffIndex, 0);
            }
            target.MarkAllStatsDirty();
            Log.Debug("Abilities", $"Abyssal Empowering={(value ? "on" : "off")}" +
                (persist ? string.Empty : " (temporary)"));
        }

        /// <summary>True while the temporary Abyssal Overcharge window drives the bar and empowerment.</summary>
        public bool OverchargeActive
        {
            get { return overchargeActive; }
        }

        /// <summary>Abyssal Overcharge grants a short, non-persistent Abyssal Empowering window.</summary>
        public bool StartOvercharge(float duration)
        {
            if (!NetworkServer.active || !body || IsEmpowered(body))
                return false;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state)
                state.abyssalEmpowering = false;
            SetRitualOverchargePercent(body, 0);
            overchargeActive = true;
            temporaryActive = true;
            temporaryRemaining = Mathf.Max(0.1f, duration);
            empoweredDuration = 0f;
            SetEmpowered(body, true, false);
            Log.Debug("Abilities", $"Abyssal Overcharge Empowering for {temporaryRemaining:0.##}s");
            return true;
        }

        /// <summary>Ends the overcharge window without a ritual explosion and clears the bar.</summary>
        public void EndOvercharge()
        {
            if (!NetworkServer.active || !body)
                return;
            bool wasActive = overchargeActive;
            overchargeActive = false;
            temporaryActive = false;
            temporaryRemaining = 0f;
            if (IsEmpowered(body))
                SetEmpowered(body, false, false);
            TerminusAbyssalEnergyMeter meter = GetComponent<TerminusAbyssalEnergyMeter>();
            if (meter)
                meter.ClearOvercharge();
            if (wasActive)
                Log.Debug("Abilities", $"Abyssal Overcharge ended after {empoweredDuration:0.##}s");
        }

        public static float ExplosionScaleFor(CharacterBody target)
        {
            TerminusAbyssalEmpowering comp = target
                ? target.GetComponent<TerminusAbyssalEmpowering>() : null;
            if (!comp)
                return 1f;
            float ramp = Mathf.Max(0.1f, TerminusTuning.AbyssalDismissalExplosionDurationRampSeconds);
            float bonus = TerminusTuning.AbyssalDismissalExplosionDurationMaxBonus *
                Mathf.Clamp01(comp.empoweredDuration / ramp);
            return 1f + bonus;
        }

        void FixedUpdate()
        {
            if (!NetworkServer.active || !body)
                return;
            if (ritualLingerRemaining > 0f)
                ritualLingerRemaining = Mathf.Max(0f,
                    ritualLingerRemaining - Time.fixedDeltaTime);
            if (!IsEmpowered(body))
            {
                if (overchargeActive)
                {
                    // Empowered ended from outside (such as a ritual dismissal):
                    // spend the remaining overcharge bar and stop the temporary window.
                    overchargeActive = false;
                    temporaryActive = false;
                    temporaryRemaining = 0f;
                    empoweredDuration = 0f;
                    TerminusAbyssalEnergyMeter meter = GetComponent<TerminusAbyssalEnergyMeter>();
                    if (meter)
                        meter.ClearOvercharge();
                }
                temporaryActive = false;
                temporaryRemaining = 0f;
                empoweredDuration = 0f;
                return;
            }
            empoweredDuration += Time.fixedDeltaTime;
            if (!temporaryActive)
                return;
            TerminusAbyssalEnergyMeter energy = GetComponent<TerminusAbyssalEnergyMeter>();
            if (overchargeActive)
            {
                // The meter drains the overcharge bar and calls EndOvercharge at 0.
                // End early if Abyssal Energy runs out first.
                if (energy && energy.meter <= 0.01f)
                    EndOvercharge();
                return;
            }
            temporaryRemaining -= Time.fixedDeltaTime;
            if (temporaryRemaining <= 0f || (energy && energy.meter <= 0.01f))
            {
                temporaryActive = false;
                temporaryRemaining = 0f;
                SetEmpowered(body, false, false);
                Log.Debug("Abilities", $"Temporary Abyssal Empowering ended after {empoweredDuration:0.##}s");
            }
        }

        /// <summary>Empowered Calamity Blast collapses into a larger abyssal rupture.</summary>
        public static void SupernovaRupture(CharacterBody owner, Vector3 position,
            float baseDamage, float blastRadius)
        {
            if (!NetworkServer.active || !owner || !IsEmpowered(owner))
                return;
            float radius = Mathf.Max(blastRadius, TerminusTuning.SupernovaBaseRadius) *
                TerminusTuning.AbyssalSupernovaRuptureRadiusMultiplier;
            float damage = baseDamage * TerminusTuning.AbyssalSupernovaRuptureDamageFraction;
            TeamIndex team = owner.teamComponent ? owner.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = owner.gameObject,
                inflictor = owner.gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.AbyssalSupernovaRuptureProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Secondary),
                crit = false
            }.Fire();
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == owner.healthComponent ||
                    seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                health.body.AddTimedBuff(RoR2Content.Buffs.Slow50,
                    TerminusTuning.AbyssalSupernovaRuptureSlowDuration);
                CharacterMotor motor = health.body.characterMotor;
                if (!motor)
                    continue;
                Vector3 pull = position - health.body.corePosition;
                pull.y = 0f;
                if (pull.sqrMagnitude < 0.01f)
                    pull = Vector3.up;
                pull = (pull.normalized + Vector3.up * 0.2f).normalized;
                motor.ApplyForce(pull * TerminusTuning.AbyssalSupernovaRupturePullForce, true, false);
            }
            GameObject effect = TerminusEffects.AbyssalDismissalExplosionFor(owner);
            if (effect)
                TerminusEffects.Spawn(effect, position, Quaternion.identity,
                    Mathf.Max(0.5f, radius / TerminusTuning.AbyssalDismissalExplosionRadius));
            TerminusAbyssalEnergyMeter.RefundEmpoweredExtraHits(owner, result.hitCount);
            TerminusEffects.SpawnShake(position, 0.9f, 0.25f, 55f);
            Log.Debug("Abilities", $"Abyssal Calamity Blast rupture radius={radius:0.##} " +
                $"damage={damage:0.#} hits={result.hitCount}");
        }

        /// <summary>Empowered Secondary hits burst into an abyssal blast.</summary>
        public static void BurstSecondary(CharacterBody owner, Vector3 position)
        {
            if (!NetworkServer.active || !owner || !IsEmpowered(owner))
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(owner);
            float radius = TerminusTuning.AbyssalSecondaryBurstRadius * sizeScale;
            TeamIndex team = owner.teamComponent ? owner.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = owner.gameObject,
                inflictor = owner.gameObject,
                baseDamage = owner.damage * TerminusTuning.AbyssalSecondaryBurstDamageCoefficient *
                    RitualDamageMultiplier(owner),
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.AbyssalSecondaryBurstProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Secondary),
                crit = false
            }.Fire();
            TerminusSeethingRage rage = owner.GetComponent<TerminusSeethingRage>();
            GameObject effect = TerminusEffects.AbyssalBurst;
            if (!effect)
            {
                effect = TerminusEffects.BlastExplosionFor(owner,
                    rage && rage.RageBonus > 0f);
            }
            TerminusEffects.Spawn(effect, position, Quaternion.identity,
                Mathf.Max(1.2f, radius / (3f * TerminusSeethingRage.BaseSizeMultiplier)));
            TerminusEffects.SpawnShake(position, 0.4f, 0.15f, 30f);
            TerminusAbyssalEnergyMeter.RefundEmpoweredExtraHits(owner, result.hitCount);
            Log.Debug("Abilities", $"Abyssal Secondary burst position={position} radius={radius:0.##} hits={result.hitCount}");
        }
    }
}
