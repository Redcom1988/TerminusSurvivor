using TerminusSurvivor.Modules;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Calamity Charges. Each charge is one extra Calamity Blast orb and is
    /// mirrored into the Secondary skill's stock, so the vanilla HUD shows the
    /// charges as pips instead of a custom UI.
    /// <para>Base cap is 4 (5 with Decimation). Each Backup Magazine adds 2 to
    /// the cap. Armor is +10 per charge up to the base cap, and +4 beyond it.</para>
    /// </summary>
    public class TerminusCalamityCharge : MonoBehaviour
    {
        CharacterBody body;

        float progress;
        int displayedCharges = -1;
        int displayedProgress = -1;

        float lingeringCharges;
        float lingerTimer;
        int displayedArmorStacks = -1;
        /// <summary>The blast sequence drains charges itself; the stock sync waits.</summary>
        public float stockSyncSuppressedUntil;
        /// <summary>While a local action is in flight, do not overwrite it from the buff stack.</summary>
        public float mirrorSuppressedUntil;
        float localChangeUntil;
        int lastServerCharges = -1;
        int lastServerProgress = -1;
        const float MirrorDelay = 1.5f;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        // Item-granted extra stock, read from the Secondary's own recalculated
        // maxStock while no charges are held. No specific item is named.
        int itemStockBonus;

        /// <summary>Charge cap before item stock bonuses.</summary>
        public int BaseMaxCharges
        {
            get { return TerminusTuning.MaxCharges; }
        }

        public int MaxCharges
        {
            get { return BaseMaxCharges + itemStockBonus; }
        }

        public int Charges
        {
            get { return Mathf.Clamp(Mathf.FloorToInt(progress + 0.0001f), 0, MaxCharges); }
        }

        public float Progress
        {
            get { return progress; }
        }

        /// <summary>Armor for a charge count, with diminishing returns past the base cap.</summary>
        public float ArmorFor(float charges)
        {
            bool undying = TerminusTalent.Has(body, TerminusTalent.Talent.Undying);
            float perPip = undying
                ? TerminusTuning.UndyingArmorPerCharge
                : TerminusTuning.ArmorPerCharge;
            return Scaled(charges, perPip);
        }

        float Scaled(float charges, float perPip)
        {
            int baseCap = BaseMaxCharges;
            float capped = Mathf.Min(charges, baseCap);
            float extra = Mathf.Max(0f, charges - baseCap);
            return (capped + extra * TerminusTuning.ChargeBeyondCapFactor) * perPip;
        }

        public float MoveSpeedBonus
        {
            get { return Scaled(Charges, TerminusTuning.MoveSpeedPerCharge); }
        }

        public float AttackSpeedBonus
        {
            get { return Scaled(Charges, TerminusTuning.AttackSpeedPerCharge); }
        }

        public void AddCharge(float amount)
        {
            if (amount <= 0f)
                return;
            // Decimation fills the Calamity Charge pips faster.
            if (TerminusTalent.Has(body, TerminusTalent.Talent.Decimation))
                amount *= TerminusTuning.DecimationChargeGainMultiplier;
            progress = Mathf.Min(MaxCharges, progress + amount);
            Log.Debug("Buffs", $"Charges {Charges}/{MaxCharges} progress={progress:0.##}");
            if (!NetworkServer.active)
                localChangeUntil = Time.time + MirrorDelay;
            if (body)
                body.MarkAllStatsDirty();
            SyncBuff();
            SyncStock();
        }

        public void ConsumeOne()
        {
            if (Charges <= 0)
                return;
            progress = Mathf.Max(0f, progress - 1f);
            // The armor of spent charges lingers for a short time, so the armor
            // drop lags behind the Calamity Blast volley.
            lingeringCharges = Mathf.Min(MaxCharges,
                (lingerTimer > 0f ? lingeringCharges : 0f) + 1f);
            lingerTimer = TerminusTuning.ChargeLingerDuration;
            GenericSkill secondary = body && body.skillLocator ? body.skillLocator.secondary : null;
            if (secondary)
                secondary.stock = Mathf.Max(0, secondary.stock - 1);
            if (!NetworkServer.active)
                localChangeUntil = Time.time + MirrorDelay;
            if (body)
                body.MarkAllStatsDirty();
            SyncBuff();
        }

        void Update()
        {
            // Clients mirror server-authoritative charges (Siphon absorbs,
            // blast spend, server-confirmed axe hits) from the synced buffs.
            if (NetworkServer.active || !body || TerminusBuffs.Calamity == null)
                return;
            if (Time.time < localChangeUntil || Time.time < mirrorSuppressedUntil)
                return;
            int charges = body.GetBuffCount(TerminusBuffs.Calamity.buffIndex);
            int partial = TerminusBuffs.ChargeProgress != null
                ? body.GetBuffCount(TerminusBuffs.ChargeProgress.buffIndex) : 0;
            lastServerCharges = charges;
            lastServerProgress = partial;
            float target = Mathf.Clamp(charges + Mathf.Clamp(partial, 0, 99) / 100f, 0f, MaxCharges);
            if (Mathf.Abs(progress - target) > 0.02f)
            {
                progress = target;
                if (body)
                    body.MarkAllStatsDirty();
                SyncStock();
            }
        }

        static readonly System.Reflection.PropertyInfo MaxStockProperty =
            typeof(GenericSkill).GetProperty("maxStock",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);

        // maxStock is publicized-private, so set it by reflection.
        static void SetMaxStock(GenericSkill skill, int value)
        {
            if (!skill || MaxStockProperty == null)
                return;
            try
            {
                MaxStockProperty.SetValue(skill, value);
            }
            catch (System.Exception exception)
            {
                Log.Warning("maxStock write failed: " + exception.Message);
            }
        }

        public void CaptureAfterRecalc()
        {
            GenericSkill secondary = body && body.skillLocator ? body.skillLocator.secondary : null;
            if (!secondary)
                return;
            // The game computed 1 + item stock here; remember the item part.
            itemStockBonus = Mathf.Max(0, secondary.maxStock - 1);
            // Only the base charge may recharge.
            SetMaxStock(secondary, 1 + Charges);
        }

        public int SpendAll()
        {
            int spent = Charges;
            if (spent <= 0)
                return 0;
            lingeringCharges = Mathf.Min(MaxCharges,
                Mathf.Max(lingerTimer > 0f ? lingeringCharges : 0f, spent));
            lingerTimer = TerminusTuning.ChargeLingerDuration;
            // Only fully charged pips are consumed; the partial one carries over.
            progress -= spent;
            if (body)
                body.MarkAllStatsDirty();
            SyncBuff();
            SyncStock(true);
            return spent;
        }

        public float ArmorBonus
        {
            get
            {
                float effective = Mathf.Max(Charges,
                    lingerTimer > 0f ? lingeringCharges : 0f);
                return ArmorFor(effective);
            }
        }

        /// <summary>Meter refills that do not touch the armor linger.</summary>
        public void AddProgressOnly(float amount)
        {
            if (amount <= 0f)
                return;
            progress = Mathf.Min(MaxCharges, progress + amount);
            SyncBuff();
            SyncStock();
        }

        void FixedUpdate()
        {
            SyncStock();
            if (lingerTimer <= 0f)
                return;
            lingerTimer -= Time.fixedDeltaTime;
            if (lingerTimer <= 0f)
            {
                lingerTimer = 0f;
                lingeringCharges = 0f;
                if (body)
                    body.MarkAllStatsDirty();
                SyncBuff();
            }
        }

        /// <summary>
        /// Charges reach the HUD through RecalculateStats (secondarySkill.bonusStockAdd),
        /// so this only fills the stock pips when a charge is gained and empties them
        /// on spend, which leaves the normal cooldown to recharge one stock.
        /// </summary>
        void SyncStock(bool afterSpend = false)
        {
            if (Time.time < stockSyncSuppressedUntil)
                return;
            GenericSkill secondary = body && body.skillLocator ? body.skillLocator.secondary : null;
            if (!secondary)
                return;
            // One base charge plus one per held charge. Item stock only raises
            // the charge cap (itemStockBonus); it never recharges.
            int target = 1 + Charges;
            SetMaxStock(secondary, target);
            if (afterSpend)
                secondary.stock = 0;
            else if (Charges > 0 && secondary.stock < target)
                secondary.stock = target;
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Calamity == null)
                return;
            int count = Charges;
            if (count != displayedCharges)
            {
                displayedCharges = count;
                body.SetBuffCount(TerminusBuffs.Calamity.buffIndex, count);
            }

            // Partial progress toward the next charge, shown as a percentage.
            if (TerminusBuffs.ChargeProgress != null)
            {
                int partial = count >= MaxCharges ? 0 : Mathf.FloorToInt((progress - count) * 100f);
                if (partial != displayedProgress)
                {
                    displayedProgress = partial;
                    body.SetBuffCount(TerminusBuffs.ChargeProgress.buffIndex, partial);
                }
            }

            // Visible white-shield stacks: held charges plus spent charge armor
            // that is still lingering.
            if (TerminusBuffs.ChargeArmor != null)
            {
                int armorStacks = Mathf.FloorToInt(Mathf.Max(Charges,
                    lingerTimer > 0f ? lingeringCharges : 0f));
                if (armorStacks != displayedArmorStacks)
                {
                    displayedArmorStacks = armorStacks;
                    body.SetBuffCount(TerminusBuffs.ChargeArmor.buffIndex, armorStacks);
                }
            }
        }
    }
}
