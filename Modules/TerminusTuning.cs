namespace TerminusSurvivor.Modules
{
    // Every number in docs/plan.md, in one place. Untested starting values.
    internal static class TerminusTuning
    {
        // Base stats.
        public const float BaseHealth = 180f;
        public const float HealthPerLevel = 54f;
        public const float BaseRegen = 2.5f;
        public const float RegenPerLevel = 0.5f;
        public const float BaseArmor = 20f;
        public const float BaseDamage = 12f;
        public const float DamagePerLevel = 2.4f;
        public const float BaseMoveSpeed = 7f;

        // Calamity Charges.
        public const int MaxCharges = 4;
        public const int DecimationMaxCharges = 5;
        public const float ArmorPerCharge = 10f;
        public const float ChargeLingerDuration = 4f;
        public const float AxeChargePerHit = 0.2f;
        public const int AxeChargeHitsPerSwingCap = 3;
        // Charges past the base cap are worth less armor (diminishing returns).
        public const float ExtraArmorPerCharge = 4f;

        // Massacre Axe.
        public const float AxeDamageCoefficient = 3.2f;
        public const float AxeDuration = 1.1f; // wiki swing interval
        public const float AxeGrace = 0.1f;     // small pause between swings
        // The swing itself ends at frame 20 of fire_01; the rest is hold and return.
        public const float AxeSwingFraction = 0.6f;
        public const float AxeProcCoefficient = 1f;
        public const float AxeRadius = 8f;
        public const float AxeBarrierFraction = 0.02f;
        public const float FleetingRadius = 12f;

        // Calamity Blast.
        public const float BlastDamageCoefficient = 2.0f;
        public const float BlastProcCoefficient = 0.7f;
        public const float BlastCooldown = 2.5f;
        public const int BlastBaseOrbs = 1;
        public const int BlastMaxOrbs = 6;
        public const float BlastRadius = 2f;
        public const float DecimationBlastRadius = 4f;
        public const float BlastMeterRefund = 8f;

        // Shatterfall.
        public const float ShatterfallDamageCoefficient = 5f;
        public const float ShatterfallRadius = 10f;
        public const float ShatterfallCooldown = 5f;
        public const float ShatterfallLeapDuration = 0.45f;
        public const float ShatterfallStun = 1f;
        public const float CrushStun = 1.5f;
        public const float ShatterfallBarrierPerEnemy = 0.05f;
        public const float ShatterfallBarrierCap = 0.25f;
        public const float CrushDamageBonus = 0.25f;

        // Power Siphon.
        public const float SiphonMax = 100f;
        public const float SiphonDrainPerSecond = 25f;
        public const float SiphonRefillPerSecond = 10f;
        public const float SiphonRefillDelay = 1f;
        public const float SiphonMinToRaise = 20f;
        public const float SiphonAbsorbRadius = 8f;
        public const float SiphonConeHalfAngle = 60f;
        public const float SiphonChargeThresholdFraction = 0.10f;
        public const float SiphonBarrierFraction = 0.05f;
        public const float SiphonGrantInterval = 0.5f;

        // Unfinished Death.
        public const float NecrosisPerNormalKill = 3f;
        public const float NecrosisPerEliteKill = 10f;
        public const float NecrosisPerBossKill = 35f;
        public const float CollapseDuration = 1.5f;
        public const float EruptionDamageCoefficient = 15f;
        public const float EruptionRadius = 15f;
        public const float EruptionHealFraction = 0.5f;
        public const float EruptionInvulnerability = 2f;

        // Undying talent.
        public const float UndyingArmor = 30f;
        public const float UndyingHealthThreshold = 0.5f;
        public const float UndyingHealPerHit = 0.015f;
        public const int UndyingHealHitsPerSwingCap = 3;
    }
}
