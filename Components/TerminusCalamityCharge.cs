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

        float lingeringCharges;
        float lingerTimer;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        static int BackupMagazines(CharacterBody characterBody)
        {
            if (!characterBody || !characterBody.inventory)
                return 0;
            ItemIndex index = ItemCatalog.FindItemIndex("BackupMagazine");
            return index != ItemIndex.None ? characterBody.inventory.GetItemCountEffective(index) : 0;
        }

        /// <summary>Charge cap before Backup Magazine.</summary>
        public int BaseMaxCharges
        {
            get
            {
                return TerminusTalent.Has(body, TerminusTalent.Talent.Decimation)
                    ? TerminusTuning.DecimationMaxCharges
                    : TerminusTuning.MaxCharges;
            }
        }

        public int MaxCharges
        {
            get { return BaseMaxCharges + 2 * BackupMagazines(body); }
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
            int baseCap = BaseMaxCharges;
            float capped = Mathf.Min(charges, baseCap);
            float extra = Mathf.Max(0f, charges - baseCap);
            return capped * TerminusTuning.ArmorPerCharge + extra * TerminusTuning.ExtraArmorPerCharge;
        }

        public void AddCharge(float amount)
        {
            if (amount <= 0f)
                return;
            progress = Mathf.Min(MaxCharges, progress + amount);
            Log.Debug("Buffs", $"Charges {Charges}/{MaxCharges} progress={progress:0.##}");
            if (body)
                body.MarkAllStatsDirty();
            SyncBuff();
            SyncStock();
        }

        public int SpendAll()
        {
            int spent = Charges;
            if (spent <= 0)
                return 0;
            lingeringCharges = spent;
            lingerTimer = TerminusTuning.ChargeLingerDuration;
            progress = 0f;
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
                if (lingerTimer > 0f)
                    return ArmorFor(lingeringCharges);
                return ArmorFor(Charges);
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
            }
        }

        /// <summary>
        /// Mirrors charges into Secondary stock: 1 base stock plus one per charge.
        /// After firing, the stock drops to 0 and only recharges back to 1.
        /// </summary>
        void SyncStock(bool afterSpend = false)
        {
            if (!body || !body.skillLocator || !body.skillLocator.secondary)
                return;
            GenericSkill secondary = body.skillLocator.secondary;
            int target = 1 + Mathf.Min(Charges, MaxCharges);
            secondary.maxStock = target;
            if (afterSpend)
                secondary.stock = 0;
            else if (Charges > 0)
                secondary.stock = target;
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Calamity == null)
                return;
            int count = Charges;
            if (count == displayedCharges)
                return;
            displayedCharges = count;
            body.SetBuffCount(TerminusBuffs.Calamity.buffIndex, count);
        }
    }
}
