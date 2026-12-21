using R2API;
using RoR2;
using TerminusSurvivor.Components;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Carries Terminus hit side effects on the vanilla damage packet through
    /// R2API modded damage types, the same pattern Cloudburst uses. This
    /// removes the extra client-to-server game-action round trip per hit.
    /// </summary>
    internal static class TerminusDamageTypes
    {
        internal static DamageAPI.ModdedDamageType AxeHit;
        internal static DamageAPI.ModdedDamageType AxeComboHit;
        internal static DamageAPI.ModdedDamageType BlastHit;
        internal static DamageAPI.ModdedDamageType DecimationHit;
        internal static DamageAPI.ModdedDamageType AxeSlamHit;
        internal static DamageAPI.ModdedDamageType SeismicSwingHit;
        internal static DamageAPI.ModdedDamageType SiphonParryHit;

        static bool initialized;

        internal static void Init()
        {
            if (initialized)
                return;
            initialized = true;
            AxeHit = DamageAPI.ReserveDamageType();
            AxeComboHit = DamageAPI.ReserveDamageType();
            BlastHit = DamageAPI.ReserveDamageType();
            DecimationHit = DamageAPI.ReserveDamageType();
            AxeSlamHit = DamageAPI.ReserveDamageType();
            SeismicSwingHit = DamageAPI.ReserveDamageType();
            SiphonParryHit = DamageAPI.ReserveDamageType();
            GlobalEventManager.onServerDamageDealt += OnServerDamageDealt;
            Log.Message("Registered Terminus modded damage types for hit effects.");
        }

        static void OnServerDamageDealt(DamageReport report)
        {
            if (!NetworkServer.active || report == null || report.damageInfo == null)
                return;
            CharacterBody attacker = report.attackerBody;
            CharacterBody victim = report.victimBody;
            if (!attacker || !victim)
                return;
            TerminusAssistTracker.Record(attacker, victim, report.damageDealt);
            if (!attacker.GetComponent<TerminusTalent>())
                return;
            DamageInfo info = report.damageInfo;
            TerminusHitTracker tracker = attacker.GetComponent<TerminusHitTracker>();
            if (!tracker)
                tracker = attacker.gameObject.AddComponent<TerminusHitTracker>();

            if (info.HasModdedDamageType(AxeHit))
            {
                if (Time.time - tracker.lastAxeHitTime > 0.15f)
                {
                    tracker.lastAxeHitTime = Time.time;
                    tracker.axeHits = 0;
                }
                int hitIndex = tracker.axeHits++;
                bool combo = info.HasModdedDamageType(AxeComboHit);
                TerminusCalamityCharge charges = attacker.GetComponent<TerminusCalamityCharge>();
                if (charges && hitIndex < TerminusTuning.AxeChargeHitsPerSwingCap)
                    charges.AddCharge(TerminusTuning.AxeChargeFractionPerHit);
                HealthComponent health = attacker.healthComponent;
                // Seismic Cleave swings heal 0.5%; its slam heals 3%.
                bool seismicSwing = info.HasModdedDamageType(SeismicSwingHit);
                bool slamHit = info.HasModdedDamageType(AxeSlamHit);
                if (health && hitIndex < TerminusTuning.AxeHealHitsPerSwingCap)
                {
                    float per = slamHit ? TerminusTuning.AxeSlamHealFractionPerHit
                        : seismicSwing ? TerminusTuning.SeismicCleaveSwingHealFractionPerHit
                        : combo ? TerminusTuning.ComboHealFractionPerHit
                        : TerminusTuning.AxeHealFractionPerHit;
                    TerminusHealth.HealFraction(health, per);
                }
                TerminusApoptosis.AddFromHit(attacker, TerminusTuning.SeethingRageHitGain);
                if (hitIndex == 0)
                {
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(attacker);
                    TerminusFleeting.Apply(attacker, TerminusTuning.FleetingRadius * sizeScale, sizeScale);
                }
            }

            if (info.HasModdedDamageType(SiphonParryHit))
            {
                // Siphon Parry converts part of its blast damage into Calamity
                // Charges, capped per cast, instead of healing.
                if (Time.time - tracker.lastParryChargeTime > 0.5f)
                {
                    tracker.lastParryChargeTime = Time.time;
                    tracker.parryChargeUsed = 0f;
                }
                TerminusCalamityCharge parryCharges = attacker.GetComponent<TerminusCalamityCharge>();
                if (parryCharges && report.damageDealt > 0f)
                {
                    float levelHealth = Mathf.Max(1f,
                        attacker.baseMaxHealth + attacker.levelMaxHealth * Mathf.Max(0f, attacker.level - 1f));
                    float threshold = Mathf.Max(1f, levelHealth * TerminusTuning.SiphonChargeThresholdFraction);
                    float gain = report.damageDealt / threshold * TerminusTuning.SiphonParryChargePerThreshold;
                    float remaining = Mathf.Max(0f,
                        TerminusTuning.SiphonParryMaxChargeFromBlast - tracker.parryChargeUsed);
                    gain = Mathf.Min(remaining, gain);
                    if (gain > 0f)
                    {
                        tracker.parryChargeUsed += gain;
                        parryCharges.AddCharge(gain);
                    }
                }
                if (Time.time - tracker.lastBlastEffectTime > 0.02f)
                {
                    tracker.lastBlastEffectTime = Time.time;
                    TerminusApoptosis.AddFromHit(attacker, TerminusTuning.SeethingRageHitGain);
                }
            }

            if (info.HasModdedDamageType(AxeSlamHit))
            {
                victim.AddTimedBuff(RoR2Content.Buffs.Slow50, TerminusTuning.AxeSlamSlowDuration);
            }

            if (info.HasModdedDamageType(BlastHit))
            {
                // One shot can hit several targets through Decimation splash;
                // apply the self reward once per bullet hit burst.
                if (Time.time - tracker.lastBlastEffectTime > 0.02f)
                {
                    tracker.lastBlastEffectTime = Time.time;
                    TerminusApoptosis.AddFromHit(attacker, TerminusTuning.SeethingRageHitGain);
                    if (attacker.healthComponent)
                    {
                        // Decimation uses its own smaller heal fraction.
                        bool decimation = info.HasModdedDamageType(DecimationHit);
                        TerminusHealth.HealFraction(attacker.healthComponent,
                            decimation ? TerminusTuning.DecimationBlastHealFraction
                                       : TerminusTuning.BlastHealFraction);
                    }
                    TerminusSiphonMeter siphon = attacker.GetComponent<TerminusSiphonMeter>();
                    if (siphon && !siphon.active)
                        siphon.AddMeter(TerminusTuning.BlastMeterRefundPoints);
                }
            }

        }
    }
}
