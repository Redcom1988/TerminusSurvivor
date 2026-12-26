using RoR2;
using RoR2.CharacterAI;
using RoR2.Projectile;
using System.Collections.Generic;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Abyssal Energy meter. Power Siphon drains it while the funnel is up;
    /// Oathbound Counter drains it while kneeling. Refills after a delay.
    /// </summary>
    public class TerminusAbyssalEnergyMeter : MonoBehaviour
    {
        public float meter = TerminusTuning.SiphonMaxPoints;
        public bool active;
        float overcharge;
        // Oathbound Counter drains the same meter without raising the funnel.
        bool oathDrain;

        CharacterBody body;
        HealthComponent healthComponent;
        InputBankTest inputBank;
        TeamComponent teamComponent;
        TerminusCalamityCharge charges;

        float refillDelay;
        float grantTimer;
        float abyssalCurseTime;
        float abyssalCurseTickTimer;
        float tauntTimer;
        int displayedStacks = -1;
        int displayedOverchargeStacks = -1;
        int lastServerStacks = -1;
        float localChangeUntil;
        const float MirrorDelay = 0.75f;

        readonly Collider[] buffer = new Collider[64];
        readonly HashSet<ProjectileController> seen = new HashSet<ProjectileController>();

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            healthComponent = GetComponent<HealthComponent>();
            inputBank = GetComponent<InputBankTest>();
            teamComponent = GetComponent<TeamComponent>();
            charges = GetComponent<TerminusCalamityCharge>();
        }

        void Start()
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (!state)
                return;
            meter = Mathf.Clamp(state.abyssalEnergy, 0f, MaxMeter);
            overcharge = Mathf.Clamp(state.abyssalOvercharge, 0f, MaxOvercharge);
            displayedStacks = -1;
            displayedOverchargeStacks = -1;
            SyncBuff();
            SyncOverchargeBuff();
        }

        void SaveMeter()
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state)
                state.abyssalEnergy = meter;
        }

        void SaveOvercharge()
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state)
                state.abyssalOvercharge = overcharge;
        }

        /// <summary>Abyssal Overcharge in 0..MaxOvercharge, synced as a hidden buff.</summary>
        public float Overcharge
        {
            get { return overcharge; }
        }

        public float MaxOvercharge
        {
            get { return Mathf.Max(1f, TerminusTuning.AbyssalOverchargeMax); }
        }

        public void ApplyClientSnapshot(float value)
        {
            if (NetworkServer.active)
                return;
            meter = Mathf.Clamp(value, 0f, MaxMeter);
            localChangeUntil = 0f;
            lastServerStacks = -1;
        }

        public float MaxMeter
        {
            get
            {
                float max = TerminusTuning.SiphonMaxPoints;
                // Extra Special stocks (Lysate Cell and anything else that adds
                // them) each add 25. This reads the final stock count, so no
                // specific item is named.
                try
                {
                    GenericSkill special = body && body.skillLocator ? body.skillLocator.special : null;
                    if (special)
                    {
                        max += Mathf.Min(ExtraSpecialStocks(), 5) * 25f;
                    }
                }
                catch
                {
                }
                return max;
            }
        }

        /// <summary>
        /// Extra Special stock. Lysate Cell (EquipmentMagazineVoid) does not add
        /// to the Special's maxStock in this game version, so it is read from the
        /// inventory as a fallback.
        /// </summary>
        int ExtraSpecialStocks()
        {
            GenericSkill special = body && body.skillLocator ? body.skillLocator.special : null;
            int stocks = special ? Mathf.Max(0, special.maxStock - 1) : 0;
            if (body && body.inventory)
            {
                ItemIndex lysate = ItemCatalog.FindItemIndex("EquipmentMagazineVoid");
                if (lysate != ItemIndex.None)
                    stocks = Mathf.Max(stocks, body.inventory.GetItemCountEffective(lysate));
            }
            return stocks;
        }

        public bool CanActivate
        {
            get { return meter >= TerminusTuning.SiphonMinToRaisePoints; }
        }

        /// <summary>Refill speed multiplier from extra Special stock and Undying held charges.</summary>
        public float RechargeMultiplier
        {
            get
            {
                GenericSkill special = body && body.skillLocator ? body.skillLocator.special : null;
                float multiplier = 1f + ExtraSpecialStocks() * TerminusTuning.SiphonRefillMultiplierPerStock;
                if (body && TerminusTalent.Has(body, TerminusTalent.Talent.Undying))
                {
                    TerminusCalamityCharge chargeComponent = charges ? charges : body.GetComponent<TerminusCalamityCharge>();
                    if (chargeComponent)
                        multiplier += chargeComponent.EffectiveCharges *
                            TerminusTuning.UndyingAbyssalRefillMultiplierPerCharge;
                }
                return multiplier;
            }
        }

        bool IsUndying
        {
            get { return body && TerminusTalent.Has(body, TerminusTalent.Talent.Undying); }
        }

        public void SetActive(bool value)
        {
            if (active == value)
                return;
            active = value;
            if (value)
                tauntTimer = 0f;
            else
                refillDelay = TerminusTuning.SiphonRefillDelay;
        }

        public void SetOathDrain(bool value)
        {
            if (oathDrain == value)
                return;
            oathDrain = value;
            if (!value && !active)
                refillDelay = TerminusTuning.SiphonRefillDelay;
        }

        public void AddMeter(float amount)
        {
            if (amount <= 0f)
                return;
            bool empowered = TerminusAbyssalEmpowering.IsEmpowered(body);
            if (empowered)
                amount *= TerminusTuning.AbyssalEmpoweringEnergyGainMultiplier;
            TerminusAbyssalEmpowering empowering = body
                ? body.GetComponent<TerminusAbyssalEmpowering>() : null;
            bool overchargeActive = empowering && empowering.OverchargeActive;
            // Overflow gain only counts while energy was already full, and only
            // from active gains (AddMeter), never from passive refill or drains.
            if (NetworkServer.active && !empowered && !overchargeActive &&
                meter >= MaxMeter - 0.01f && TerminusTuning.AbyssalOverchargeGainMultiplier > 0f)
            {
                AddOvercharge(amount * TerminusTuning.AbyssalOverchargeGainMultiplier);
            }
            meter = Mathf.Min(MaxMeter, meter + amount);
            SaveMeter();
            if (!NetworkServer.active)
                localChangeUntil = Time.time + MirrorDelay;
            SyncBuff();
        }

        void AddOvercharge(float amount)
        {
            if (!NetworkServer.active || amount <= 0f)
                return;
            overcharge = Mathf.Min(MaxOvercharge, overcharge + amount);
            SaveOvercharge();
            SyncOverchargeBuff();
            if (overcharge >= MaxOvercharge - 0.001f)
                BeginOvercharge();
        }

        void BeginOvercharge()
        {
            if (!NetworkServer.active || !body)
                return;
            // With Abyssal Ritual equipped, only the ritual starts empowerment.
            if (TerminusAbyssalEmpowering.IsAbyssalRitualEquipped(body))
                return;
            TerminusAbyssalEmpowering empowering = body.GetComponent<TerminusAbyssalEmpowering>();
            if (!empowering || TerminusAbyssalEmpowering.IsEmpowered(body) || empowering.OverchargeActive)
                return;
            overcharge = MaxOvercharge;
            float drain = Mathf.Max(0.1f, TerminusTuning.AbyssalOverchargeDrainPerSecond);
            float duration = MaxOvercharge / drain;
            if (empowering.StartOvercharge(duration))
            {
                SaveOvercharge();
                SyncOverchargeBuff();
                Log.Debug("Abilities", $"Abyssal Overcharge full: empowering for {duration:0.##}s");
            }
        }

        /// <summary>Called by Abyssal Empowering when an overcharge window ends.</summary>
        public void ClearOvercharge()
        {
            overcharge = 0f;
            SaveOvercharge();
            SyncOverchargeBuff();
        }

        /// <summary>Restores a fraction of max Abyssal Energy. Used by ability hits.</summary>
        public void AddEnergyFraction(float fraction)
        {
            if (fraction > 0f)
                AddMeter(MaxMeter * fraction);
        }

        /// <summary>
        /// Shared Abyssal Energy refund for every ability hit. Extra fraction
        /// is added once per burst, such as Calamity Bullet direct-hit refund.
        /// </summary>
        public static void RefundHitEnergy(CharacterBody body, int hits = 1,
            float extraFraction = 0f)
        {
            if (!body || hits <= 0)
                return;
            TerminusAbyssalEnergyMeter siphon = body.GetComponent<TerminusAbyssalEnergyMeter>();
            if (!siphon)
                return;
            siphon.AddEnergyFraction(
                TerminusTuning.AbyssalEnergyHitRefundFraction * hits + extraFraction);
        }

        /// <summary>
        /// Abyssal Empowering bonus effects restore half of the normal hit
        /// energy and Calamity Charge per enemy hit, stacking with the direct
        /// hit. Charge gain is capped per effect burst.
        /// </summary>
        public static void RefundEmpoweredExtraHits(CharacterBody body, int hits = 1)
        {
            if (!body || hits <= 0)
                return;
            TerminusAbyssalEnergyMeter siphon = body.GetComponent<TerminusAbyssalEnergyMeter>();
            if (siphon)
            {
                siphon.AddEnergyFraction(TerminusTuning.AbyssalEnergyHitRefundFraction *
                    TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier * hits);
            }
            TerminusCalamityCharge charges = body.GetComponent<TerminusCalamityCharge>();
            if (charges && TerminusTuning.AxeChargeFractionPerHit > 0f)
            {
                int chargeHits = Mathf.Min(hits,
                    Mathf.Max(0, TerminusTuning.AbyssalEmpoweredExtraChargeHitCap));
                charges.AddCharge(TerminusTuning.AxeChargeFractionPerHit *
                    TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier * chargeHits);
            }
        }

        /// <summary>Refills the meter, used when Terminus revives.</summary>
        public void RefillFull()
        {
            meter = MaxMeter;
            refillDelay = 0f;
            SaveMeter();
            if (!NetworkServer.active)
                localChangeUntil = Time.time + MirrorDelay;
            SyncBuff();
        }

        void MirrorServerMeter()
        {
            if (NetworkServer.active || !body || TerminusBuffs.Siphon == null)
                return;
            int stacks = body.GetBuffCount(TerminusBuffs.Siphon.buffIndex);
            lastServerStacks = stacks;
            // Correct real drift (missed refunds, revives, late join) without
            // overwriting the smooth local drain/refill every frame. Keep the
            // local fractional part instead of snapping to the integer buff.
            if (Time.time >= localChangeUntil)
            {
                float fraction = meter - Mathf.Floor(meter);
                float corrected = stacks + fraction;
                if (Mathf.Abs(meter - corrected) > 1.25f)
                    meter = Mathf.Clamp(corrected, 0f, MaxMeter);
            }
        }

        void MirrorServerOvercharge()
        {
            if (NetworkServer.active || !body || TerminusBuffs.Overcharge == null)
                return;
            int stacks = body.GetBuffCount(TerminusBuffs.Overcharge.buffIndex);
            overcharge = Mathf.Clamp(stacks, 0f, MaxOvercharge);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            MirrorServerMeter();
            MirrorServerOvercharge();

            bool draining = active || oathDrain;
            EntityStateMachine special = body ? EntityStateMachine.FindByCustomName(body.gameObject, "Special") : null;
            TerminusSurvivor.SkillStates.AbyssalRitual ritual = special
                ? special.state as TerminusSurvivor.SkillStates.AbyssalRitual : null;
            bool ritualing = ritual != null && ritual.IsChanneling;
            bool empowered = TerminusAbyssalEmpowering.IsEmpowered(body) && !ritualing;
            if (draining)
            {
                float drainMultiplier = IsUndying ? TerminusTuning.UndyingAbyssalDrainMultiplier : 1f;
                meter -= TerminusTuning.SiphonDrainPerSecond * drainMultiplier * dt;
                if (NetworkServer.active && active)
                {
                    AbsorbProjectiles();
                    tauntTimer -= dt;
                    if (tauntTimer <= 0f)
                    {
                        tauntTimer = Mathf.Max(0.05f, TerminusTuning.SiphonTauntInterval);
                        TauntEnemies();
                    }
                }
            }
            if (empowered)
            {
                meter -= TerminusTuning.AbyssalEmpoweringDrainPerSecond *
                    TerminusAbyssalEmpowering.RitualEnergyDrainMultiplier(body) * dt;
                if (NetworkServer.active)
                    UpdateAbyssalCurse(dt);
            }
            else
            {
                abyssalCurseTime = 0f;
                abyssalCurseTickTimer = 0f;
            }
            if (NetworkServer.active)
            {
                TerminusAbyssalEmpowering empowering = body
                    ? body.GetComponent<TerminusAbyssalEmpowering>() : null;
                if (empowering && empowering.OverchargeActive)
                {
                    overcharge -= TerminusTuning.AbyssalOverchargeDrainPerSecond * dt;
                    if (overcharge <= 0f)
                    {
                        overcharge = 0f;
                        empowering.EndOvercharge();
                    }
                    SaveOvercharge();
                    SyncOverchargeBuff();
                }
            }
            if (!draining && !empowered)
            {
                if (refillDelay > 0f)
                    refillDelay -= dt;
                else
                    meter += TerminusTuning.SiphonRefillPerSecond * RechargeMultiplier * dt;
            }

            meter = Mathf.Clamp(meter, 0f, MaxMeter);
            if (active && meter <= 0f)
                active = false;

            if (grantTimer > 0f)
                grantTimer -= dt;

            if (NetworkServer.active)
                SaveMeter();
            SyncBuff();
        }

        void UpdateAbyssalCurse(float dt)
        {
            HealthComponent health = body ? body.healthComponent : null;
            if (!health || !health.alive)
                return;
            if (meter > 0.001f)
            {
                abyssalCurseTime = 0f;
                abyssalCurseTickTimer = 0f;
                return;
            }
            abyssalCurseTime += dt;
            abyssalCurseTickTimer -= dt;
            float interval = Mathf.Max(0.1f, TerminusTuning.AbyssalEmpoweringCurseTickInterval);
            while (abyssalCurseTickTimer <= 0f && health.alive)
            {
                abyssalCurseTickTimer += interval;
                float dps = TerminusTuning.AbyssalEmpoweringCurseBaseFractionPerSecond +
                    abyssalCurseTime * TerminusTuning.AbyssalEmpoweringCurseRampPerSecond;
                float damage = TerminusHealth.EffectiveMaxHealth(health) * dps * interval;
                health.TakeDamage(new DamageInfo
                {
                    attacker = body.gameObject,
                    inflictor = body.gameObject,
                    damage = damage,
                    position = body.corePosition,
                    force = Vector3.zero,
                    procCoefficient = 0f,
                    damageType = new DamageTypeCombo(
                        DamageType.BypassArmor | DamageType.BypassBlock |
                        DamageType.BypassOneShotProtection,
                        DamageTypeExtended.BypassDamageCalculations,
                        DamageSource.Primary)
                });
            }
        }

        /// <summary>
        /// While Siphon is raised, force nearby enemies in front to attack
        /// Terminus. Projectiles then feed the Siphon.
        /// </summary>
        void TauntEnemies()
        {
            if (!body || !NetworkServer.active)
                return;
            float radius = TerminusTuning.SiphonTauntRadius * Mathf.Max(1f, body.currentScale);
            float radiusSq = radius * radius;
            float minDot = Mathf.Cos(TerminusTuning.SiphonTauntHalfAngle * Mathf.Deg2Rad);
            Vector3 origin = body.corePosition;
            Vector3 flatAim = GetAimDirection();
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude < 0.0001f)
                flatAim = transform.forward;
            flatAim.Normalize();
            TeamIndex myTeam = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player;
            System.Collections.Generic.List<CharacterBody> bodies = InstanceTracker.GetInstancesList<CharacterBody>();
            for (int i = 0; i < bodies.Count; i++)
            {
                CharacterBody other = bodies[i];
                if (!other || other == body || !other.healthComponent || !other.healthComponent.alive)
                    continue;
                if (other.teamComponent && other.teamComponent.teamIndex == myTeam)
                    continue;
                CharacterMaster master = other.master;
                BaseAI ai = master ? master.GetComponent<BaseAI>() : null;
                if (!ai)
                    continue;
                Vector3 to = other.corePosition - origin;
                to.y = 0f;
                if (to.sqrMagnitude > radiusSq || to.sqrMagnitude < 0.04f)
                    continue;
                if (Vector3.Dot(to.normalized, flatAim) < minDot)
                    continue;
                if (DLC3Content.Buffs.Taunted)
                    other.AddTimedBuff(DLC3Content.Buffs.Taunted, TerminusTuning.SiphonTauntDuration);
                ai.customTarget.gameObject = body.gameObject;
                ai.currentEnemy.gameObject = body.gameObject;
                ai.enemyAttention = ai.enemyAttentionDuration;
            }
        }

        Vector3 GetAimDirection()
        {
            Vector3 aim = inputBank ? inputBank.aimDirection : Vector3.zero;
            if (aim.sqrMagnitude < 0.0001f)
                aim = transform.forward;
            return aim.normalized;
        }

        void AbsorbProjectiles()
        {
            float sizeScale = body ? Mathf.Max(1f, body.currentScale) : 1f;
            Vector3 origin = transform.position + Vector3.up * (1.5f * sizeScale);
            Vector3 aim = GetAimDirection();
            float minDot = Mathf.Cos(TerminusTuning.SiphonConeHalfAngle * Mathf.Deg2Rad);

            int count = Physics.OverlapSphereNonAlloc(origin, TerminusTuning.SiphonAbsorbRadius * sizeScale,
                buffer, LayerIndex.projectile.mask, QueryTriggerInteraction.Collide);

            seen.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider collider = buffer[i];
                if (!collider)
                    continue;
                ProjectileController projectile = collider.GetComponentInParent<ProjectileController>();
                if (!projectile || !projectile.gameObject || seen.Contains(projectile))
                    continue;
                seen.Add(projectile);

                if (projectile.owner == gameObject)
                    continue;

                TeamFilter filter = projectile.GetComponent<TeamFilter>();
                if (filter && teamComponent && filter.teamIndex == teamComponent.teamIndex)
                    continue;

                Vector3 to = projectile.transform.position - origin;
                if (to.sqrMagnitude < 0.0001f)
                    continue;
                if (Vector3.Dot(to.normalized, aim) < minDot)
                    continue;

                ProjectileDamage damage = projectile.GetComponent<ProjectileDamage>();
                float absorbed = damage ? Mathf.Max(1f, damage.damage) : 10f;

                NetworkServer.Destroy(projectile.gameObject);
                AbsorbAmount(absorbed);
            }
        }

        void AbsorbAmount(float amount)
        {
            float threshold = Mathf.Max(1f,
                LevelHealth() * TerminusTuning.SiphonChargeThresholdFraction);

            // Proportional to absorbed damage, not whole charges per threshold.
            if (charges)
            {
                float gainMultiplier = IsUndying ? TerminusTuning.UndyingAbyssalChargeGainMultiplier : 1f;
                charges.AddCharge(amount / threshold * TerminusTuning.SiphonChargeGainMultiplier * gainMultiplier);
            }

            // Charge sound stays rate-limited. No barrier: sustain comes from the
            // axe swing and Calamity Blast.
            if (grantTimer > 0f)
                return;
            grantTimer = TerminusTuning.SiphonGrantInterval;
            // Server-side event: hosts get the local echo, clients get the relay.
            if (body)
                Networking.NetVfxSpawn.Send(body, 6, 0, transform.position,
                    Quaternion.identity, Vector3.one);
        }

        /// <summary>
        /// Absorbs attacks from the front. Close melee hits still land on the
        /// body, but they feed Siphon charge just like ranged hits.
        /// </summary>
        public bool TryAbsorbHit(DamageInfo damageInfo)
        {
            if (!NetworkServer.active)
                return false;
            if (!active || !body || damageInfo == null || damageInfo.damage <= 0f)
                return false;

            DamageType flags = damageInfo.damageType.damageType;
            if ((flags & (DamageType.DoT | DamageType.FallDamage | DamageType.OutOfBounds)) != 0)
                return false;
            if (damageInfo.attacker == gameObject)
                return false;

            float sizeScale = body ? Mathf.Max(1f, body.currentScale) : 1f;
            Vector3 origin = transform.position + Vector3.up * (1.5f * sizeScale);
            GameObject sourceObject = damageInfo.attacker
                ? damageInfo.attacker
                : damageInfo.inflictor;
            Vector3 source = sourceObject
                ? sourceObject.transform.position
                : damageInfo.position;
            Vector3 toSource = source - origin;
            float distance = toSource.magnitude;
            Vector3 aim = GetAimDirection();
            float minDot = Mathf.Cos(TerminusTuning.SiphonConeHalfAngle * Mathf.Deg2Rad);
            if (toSource.sqrMagnitude > 0.0001f && Vector3.Dot(toSource.normalized, aim) < minDot)
                return false;

            float amount = damageInfo.damage;
            if (distance < 3f)
            {
                // Close melee collision: feed Siphon charge, but do not block
                // the hit. The hitbox collision still lands on Terminus.
                AbsorbAmount(amount);
                Log.Debug("Buffs", $"Siphon drained melee {amount:0.#} damage from {distance:0.#}m without blocking it.");
                return false;
            }

            damageInfo.damage = 0f;
            AbsorbAmount(amount);
            Log.Debug("Buffs", $"Siphon absorbed {amount:0.#} damage from {distance:0.#}m.");
            return true;
        }

        float LevelHealth()
        {
            if (!body)
                return 100f;
            return Mathf.Max(1f, body.baseMaxHealth + body.levelMaxHealth * Mathf.Max(0f, body.level - 1f));
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Siphon == null)
                return;
            // One stack per meter point, drawn as a percentage.
            int stacks = Mathf.Clamp(Mathf.FloorToInt(meter), 0, Mathf.FloorToInt(MaxMeter));
            if (stacks == displayedStacks)
                return;
            displayedStacks = stacks;
            body.SetBuffCount(TerminusBuffs.Siphon.buffIndex, stacks);
        }

        void SyncOverchargeBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Overcharge == null)
                return;
            // One stack per percent so clients can draw the overcharge bar.
            int stacks = Mathf.Clamp(Mathf.CeilToInt(overcharge), 0,
                Mathf.CeilToInt(MaxOvercharge));
            if (stacks == displayedOverchargeStacks)
                return;
            displayedOverchargeStacks = stacks;
            body.SetBuffCount(TerminusBuffs.Overcharge.buffIndex, stacks);
        }
    }
}
