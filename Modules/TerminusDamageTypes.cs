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
        internal static DamageAPI.ModdedDamageType SupernovaHit;
        internal static DamageAPI.ModdedDamageType DecimationHit;
        internal static DamageAPI.ModdedDamageType AxeSlamHit;
        internal static DamageAPI.ModdedDamageType SeismicSwingHit;
        internal static DamageAPI.ModdedDamageType BoulderHit;
        internal static DamageAPI.ModdedDamageType BeamHit;

        static bool initialized;

        internal static void Init()
        {
            if (initialized)
                return;
            initialized = true;
            AxeHit = DamageAPI.ReserveDamageType();
            AxeComboHit = DamageAPI.ReserveDamageType();
            BlastHit = DamageAPI.ReserveDamageType();
            SupernovaHit = DamageAPI.ReserveDamageType();
            DecimationHit = DamageAPI.ReserveDamageType();
            AxeSlamHit = DamageAPI.ReserveDamageType();
            SeismicSwingHit = DamageAPI.ReserveDamageType();
            BoulderHit = DamageAPI.ReserveDamageType();
            BeamHit = DamageAPI.ReserveDamageType();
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
                TerminusApoptosis.AddFromHit(attacker, TerminusTuning.ApoptosisHitGain);
                TerminusAbyssalEnergyMeter.RefundHitEnergy(attacker);
                if (hitIndex == 0)
                {
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(attacker);
                    TerminusFleeting.Apply(attacker, TerminusTuning.FleetingRadius * sizeScale, sizeScale);
                }
            }

            if (info.HasModdedDamageType(AxeSlamHit))
            {
                victim.AddTimedBuff(RoR2Content.Buffs.Slow50, TerminusTuning.AxeSlamSlowDuration);
            }

            if (info.HasModdedDamageType(BlastHit))
            {
                bool supernovaHit = info.HasModdedDamageType(SupernovaHit);
                // One shot can hit several targets through Decimation splash;
                // apply the self reward once per bullet hit burst.
                if (Time.time - tracker.lastBlastEffectTime > 0.02f)
                {
                    tracker.lastBlastEffectTime = Time.time;
                    TerminusApoptosis.AddFromHit(attacker, TerminusTuning.ApoptosisHitGain);
                    if (!supernovaHit)
                        TerminusAbyssalEmpowering.BurstSecondary(attacker,
                            report.damageInfo.position);
                    if (attacker.healthComponent)
                    {
                        // Decimation uses its own smaller heal fraction.
                        bool decimation = info.HasModdedDamageType(DecimationHit);
                        TerminusHealth.HealFraction(attacker.healthComponent,
                            decimation ? TerminusTuning.DecimationBlastHealFraction
                                       : TerminusTuning.BlastHealFraction);
                    }
                    if (!supernovaHit)
                        TerminusAbyssalEnergyMeter.RefundHitEnergy(attacker, 1,
                            TerminusTuning.BlastMeterRefundFraction);
                }
                if (supernovaHit)
                    TerminusAbyssalEnergyMeter.RefundHitEnergy(attacker, 1,
                        TerminusTuning.BlastSupernovaMeterRefundFraction);
            }

            if (info.HasModdedDamageType(BoulderHit))
            {
                TerminusApoptosis.AddFromHit(attacker, TerminusTuning.ApoptosisHitGain);
                TerminusAbyssalEnergyMeter.RefundHitEnergy(attacker);
            }

            if (info.HasModdedDamageType(BeamHit))
            {
                // Empowered beam: half of the normal hit refund and charge,
                // stacking with the melee hit that fired it.
                TerminusAbyssalEnergyMeter.RefundEmpoweredExtraHits(attacker);
                float sizeScale = TerminusSeethingRage.RangeScaleFactor(attacker);
                TerminusFleeting.Apply(attacker, TerminusTuning.FleetingRadius * sizeScale,
                    sizeScale);
                Log.Debug("Abilities", $"Abyssal beam hit victim={victim.name} grounded radius={(TerminusTuning.FleetingRadius * sizeScale):0.#}");
            }

        }
    }
}
