using TerminusSurvivor.Modules;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Calamity Charges: up to 4 (5 with Decimation), each worth +10 armor.
    /// Spending them keeps the armor for a few seconds.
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

        public int MaxCharges
        {
            get
            {
                return TerminusTalent.Has(body, TerminusTalent.Talent.Decimation)
                    ? TerminusTuning.DecimationMaxCharges
                    : TerminusTuning.MaxCharges;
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

        public void AddCharge(float amount)
        {
            if (amount <= 0f)
                return;
            progress = Mathf.Min(MaxCharges, progress + amount);
            Log.Debug("Buffs", $"Charges {Charges}/{MaxCharges} progress={progress:0.##}");
            if (body)
                body.MarkAllStatsDirty();
            SyncBuff();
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
            return spent;
        }

        public float ArmorBonus
        {
            get
            {
                if (lingerTimer > 0f)
                    return lingeringCharges * TerminusTuning.ArmorPerCharge;
                return Charges * TerminusTuning.ArmorPerCharge;
            }
        }

        void FixedUpdate()
        {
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
