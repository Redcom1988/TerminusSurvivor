using TerminusSurvivor.Modules;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Calamity Charges. Each charge is one extra Calamity Blast shot or adds
    /// damage and radius to Calamity Supernova, and is mirrored into the
    /// Secondary skill's stock, so the vanilla HUD shows the charges as pips
    /// instead of a custom UI.
    /// <para>Base cap is 4. Each Backup Magazine adds 2 to the cap.</para>
    /// </summary>
    public class TerminusCalamityCharge : MonoBehaviour
    {
        CharacterBody body;

        float progress;
        int displayedCharges = -1;
        int displayedProgress = -1;

        int displayedArmorStacks = -1;
        TemporaryOverlayInstance armorOverlay;
        int armorOverlaySkin = -1;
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

        void Start()
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (!state)
                return;
            progress = Mathf.Max(0f, state.calamityProgress);
            displayedCharges = -1;
            displayedProgress = -1;
            displayedArmorStacks = -1;
            SyncBuff();
            SyncStock();
            body.MarkAllStatsDirty();
        }

        void SaveState()
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state)
                state.calamityProgress = progress;
        }

        public void ApplyClientSnapshot(float value)
        {
            if (NetworkServer.active)
                return;
            progress = Mathf.Max(0f, value);
            localChangeUntil = 0f;
            mirrorSuppressedUntil = 0f;
            stockSyncSuppressedUntil = 0f;
            lastServerCharges = -1;
            lastServerProgress = -1;
            if (body)
            {
                body.MarkAllStatsDirty();
                SyncStock();
            }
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
            get
            {
                int baseCap = Mathf.RoundToInt(BaseMaxCharges *
                    Mathf.Max(1f, TerminusTuning.DecimationChargeCapacityMultiplier));
                int cap = BaseMaxCharges + itemStockBonus;
                if (body && TerminusTalent.Has(body, TerminusTalent.Talent.Decimation))
                {
                    cap = baseCap + Mathf.RoundToInt(itemStockBonus *
                        Mathf.Max(0f, TerminusTuning.DecimationStockIncreaseMultiplier));
                }
                return Mathf.Max(1, cap);
            }
        }

        /// <summary>Base Secondary stocks: 1 normally, 2 with Decimation.</summary>
        public int BaseStockCount
        {
            get
            {
                return body && TerminusTalent.Has(body, TerminusTalent.Talent.Decimation)
                    ? Mathf.Max(1, TerminusTuning.DecimationBaseStockCount) : 1;
            }
        }

        public int Charges
        {
            get { return Mathf.Clamp(Mathf.FloorToInt(progress + 0.0001f), 0, MaxCharges); }
        }

        public float Progress
        {
            get { return progress; }
        }

        /// <summary>Effective charges for held-charge bonuses, with diminishing returns past the base cap.</summary>
        public float EffectiveCharges
        {
            get { return Scaled(Charges, 1f); }
        }

        /// <summary>Undying armor for held charges, with diminishing returns past the base cap.</summary>
        public float ArmorFor(float charges)
        {
            if (!TerminusTalent.Has(body, TerminusTalent.Talent.Undying))
                return 0f;
            return Scaled(charges, TerminusTuning.UndyingArmorPerCharge);
        }

        float Scaled(float charges, float perPip)
        {
            int baseCap = BaseMaxCharges;
            float capped = Mathf.Min(charges, baseCap);
            float extra = Mathf.Max(0f, charges - baseCap);
            return (capped + extra * TerminusTuning.ChargeBeyondCapFactor) * perPip;
        }

        public void AddCharge(float amount)
        {
            if (amount <= 0f)
                return;
            // Decimation: flat double Calamity Charge gain.
            if (TerminusTalent.Has(body, TerminusTalent.Talent.Decimation))
                amount *= Mathf.Max(0f, TerminusTuning.DecimationChargeGainMultiplier);
            progress = Mathf.Min(MaxCharges, progress + amount);
            SaveState();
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
            SaveState();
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
            UpdateArmorVisual(Time.deltaTime);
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

        void UpdateArmorVisual(float dt)
        {
            if (!body)
                return;
            bool undying = TerminusTalent.Has(body, TerminusTalent.Talent.Undying);
            int charges = undying ? Charges : 0;
            if (charges <= 0)
            {
                ClearArmorOverlay();
                return;
            }
            int skin = body.skinIndex >= 1 ? 1 : 0;
            if (armorOverlay != null && armorOverlaySkin == skin)
                return;
            ClearArmorOverlay();
            CharacterModel model = null;
            Transform modelTransform = body.modelLocator ? body.modelLocator.modelTransform : null;
            if (modelTransform)
                model = modelTransform.GetComponent<CharacterModel>();
            if (!model)
                model = body.GetComponentInChildren<CharacterModel>();
            Material material = TerminusEffects.AbyssalArmorOverlayFor(body);
            if (!model || !material)
                return;
            // Same body overlay the shield items use (void purple for default,
            // PSG blue for Abominable), kept on while Abyssal Armor is active.
            TemporaryOverlayInstance overlay = new TemporaryOverlayInstance(body.gameObject);
            overlay.originalMaterial = material;
            overlay.inspectorCharacterModel = model;
            overlay.animateShaderAlpha = false;
            overlay.Start();
            armorOverlay = overlay;
            armorOverlaySkin = skin;
            Log.Debug("Talents", $"Abyssal Armor shield overlay charges={charges} " +
                $"material={(material ? material.name : "none")}");
        }

        void ClearArmorOverlay()
        {
            if (armorOverlay != null)
            {
                armorOverlay.CleanupEffect();
                armorOverlay = null;
            }
            armorOverlaySkin = -1;
        }

        void OnDestroy()
        {
            ClearArmorOverlay();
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
            if (progress > MaxCharges)
                progress = MaxCharges;
            SaveState();
            // Only the base stocks may recharge.
            SetMaxStock(secondary, BaseStockCount + Charges);
        }

        public int SpendAll()
        {
            int spent = Charges;
            if (spent <= 0)
                return 0;
            // Only fully charged pips are consumed; the partial one carries over.
            progress -= spent;
            SaveState();
            if (!NetworkServer.active)
                localChangeUntil = Time.time + MirrorDelay;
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
                if (!TerminusTalent.Has(body, TerminusTalent.Talent.Undying))
                    return 0f;
                return ArmorFor(Charges);
            }
        }

        /// <summary>Meter refills that do not touch the armor linger.</summary>
        public void AddProgressOnly(float amount)
        {
            if (amount <= 0f)
                return;
            progress = Mathf.Min(MaxCharges, progress + amount);
            SaveState();
            SyncBuff();
            SyncStock();
        }

        void FixedUpdate()
        {
            SyncStock();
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
            // Base stocks plus one per held charge. Item stock only raises
            // the charge cap (itemStockBonus); it never recharges.
            int target = BaseStockCount + Charges;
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

            // White-shield stacks show Undying held-charge armor only.
            if (TerminusBuffs.ChargeArmor != null)
            {
                int armorStacks = TerminusTalent.Has(body, TerminusTalent.Talent.Undying) ? Charges : 0;
                if (armorStacks != displayedArmorStacks)
                {
                    displayedArmorStacks = armorStacks;
                    body.SetBuffCount(TerminusBuffs.ChargeArmor.buffIndex, armorStacks);
                }
            }
        }
    }
}
