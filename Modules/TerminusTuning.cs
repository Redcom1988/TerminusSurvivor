namespace TerminusSurvivor.Modules
{
    // Every number in docs/plan.md, in one place. Untested starting values.
    internal static class TerminusTuning
    {
        // Base stats.
        public static float BaseHealth = 180f;
        public static float HealthPerLevel = 54f;
        public static float BaseRegen = 2.5f;
        public static float RegenPerLevel = 0.5f;
        public static float BaseArmor = 20f;
        public static float BaseDamage = 12f;
        public static float DamagePerLevel = 2.4f;
        public static float BaseMoveSpeed = 7f;

        // Calamity Charges.
        public static int MaxCharges = 4;
        public static float ArmorPerCharge = 6f;
        public static float UndyingArmorPerCharge = 8f;
        public static float ChargeLingerDuration = 4f;
        public static float AxeChargePerHit = 0.2f;
        public static int AxeChargeHitsPerSwingCap = 4;
        // Charges past the base cap are worth less armor (diminishing returns).
        public static float ChargeBeyondCapFactor = 0.4f;
        public static float MoveSpeedPerCharge = 0.07f;
        public static float AttackSpeedPerCharge = 0.04f;

        // Nudges the model up (+) or down (-) after grounding.
        public static float ModelGroundOffset = -0.2f;
        public static float FootstepContactHeight = 0.15f;
        public static float FootstepDustForwardOffset = 0.3f;

        // Massacre Axe.
        public static float AxeDamageCoefficient = 3.2f;
        public static float AxeDuration = 1.1f; // wiki swing interval
        public static float AxeGrace = 0.1f;     // small pause between swings
        public static float AxeFeedbackDelay = 0.1f; // fire_01 startup lag
        // The second combo swing is quicker.
        public static float ComboFinisherDurationMult = 0.8f;
        public static float ComboFinisherGraceMult = 0.5f;
        // Rolls the swing VFX about its forward axis (90 makes the disc horizontal).
        public static float SwingVfxRoll = 0f;
        // Torso pitch during swings (1 = the pitch split across spine, neck, head).
        public static float TorsoAimMultiplier = 1f;
        // Primary can be cancelled into Secondary or Special after this time.
        public static float AxeCancelWindow = 0.35f;
        // The swing itself ends at frame 20 of fire_01; the rest is hold and return.
        public static float AxeSwingFraction = 0.6f;
        public static float AxeProcCoefficient = 1f;
        public static float AxeRadius = 8f;
        public static float FleetingRadius = 12f;

        // Camera pivot lift above the vanilla Commando pivot (model is 2.3x tall).
        public static float CameraPivotLift = 0.9f;

        // Calamity Blast.
        public static float BlastDamageCoefficient = 2.0f;
        public static float BlastProcCoefficient = 0.7f;
        public static float DecimationTracerProcCoefficient = 0.5f;
        public static float DecimationBlastHealFraction = 0.0075f;
        public static float BlastHealFraction = 0.015f;
        public static float BlastCooldown = 2f;
        public static float BlastSpeed = 400f;
        public static float BlastShakeAmplitude = 0.25f;
        public static float BlastMuzzleForwardOffset = 0.6f;
        public static float BlastTracerSpeed = 2000f;
        public static float BlastShotInterval = 0.075f;
        public static float DecimationStagger = 0.04f;
        public static int BlastBaseTracers = 1;
        // Decimation: two orbs per shot, each weaker.
        public static int DecimationTracersPerShot = 2;
        public static float DecimationBlastDamageCoefficient = 1.5f;
        public static int BlastMaxTracers = 6;
        public static float BlastRadius = 2f;
        public static float DecimationBlastRadius = 4f;
        public static float BlastMeterRefund = 8f;

        // Shatterfall.
        public static float ShatterfallDamageCoefficient = 5f;
        public static float ShatterfallRadius = 10f;
        // Default slam: small body AoE plus a forward fault line.
        public static float ShatterfallImpactRadius = 4f;
        // Crush slam: one big AoE, no fault line.
        public static float CrushRadius = 14f;
        public static float CrushShockwaveProcCoefficient = 0.7f;
        public static float CrushCooldownPerKill = 1f;
        public static float CrushCooldownPerHit = 0.25f;
        public static float CrushLaunchForce = 900f;
        public static float CrushWeakenDuration = 6f;
        public static float ShatterfallRecovery = 0.25f;
        public static float ShatterfallForwardFactor = 0.65f;
        public static float ShatterfallSprintMultiplier = 1.6f;
        public static float ShatterfallMomentumCarry = 0.25f;
        public static float ShatterfallMaxHorizontalSpeed = 40f;
        public static float ShatterfallCooldown = 12f;
        public static float ShatterfallLeapDuration = 0.45f;
        public static float ShatterfallStun = 1f;
        public static float CrushStun = 1.5f;
        public static float ShatterfallBarrierPerEnemy = 0.05f;
        public static float ShatterfallBarrierCap = 0.25f;
        public static float CrushDamageBonus = 0.25f;

        // Power Siphon.
        public static float SiphonMax = 100f;
        public static float SiphonDrainPerSecond = 22.5f;
        public static float SiphonRefillPerSecond = 6.25f;
        // Extra Special stock (Lysate Cell and similar) also speeds the refill.
        public static float SiphonRefillPerStock = 0.25f;
        public static float SiphonVfxScaleMultiplier = 2.25f;
        // Visual-only offsets from the absorb origin, in metres at scale 1.
        public static float SiphonVfxForwardOffset = 2f;
        public static float SiphonVfxSideOffset = 0.8f;
        public static float SiphonVfxVerticalOffset = -0.9f;
        // Size at which the Siphon VFX is considered 1:1.
        public static float SiphonVfxReferenceScale = 3.2f;
        public static float SiphonRefillDelay = 0f;
        public static float SiphonMinToRaise = 20f;
        public static float SiphonAbsorbRadius = 6f;
        public static float SiphonConeHalfAngle = 50f;
        public static float SiphonActivationPushRadius = 3.5f;
        public static float SiphonActivationPushForce = 900f;
        public static float SiphonChargeThresholdFraction = 0.2f;
        // Absorbed damage converts to pips at this rate (1 = full conversion).
        public static float SiphonChargeGainScale = 0.25f;
        public static float SiphonBarrierFraction = 0.05f;
        public static float SiphonGrantInterval = 0.5f;

        // Reanimate.
        public static float ApoptosisPerNormalKill = 3f;
        public static float ApoptosisPerEliteKill = 10f;
        public static float ApoptosisPerBossKill = 35f;
        public static float CollapseDuration = 1.5f;
        // Real clip lengths at 30 fps: assemble 54 frames, charge 21.
        public static float ReanimateAssembleDuration = 1.8f;
        public static float ReanimateChargeDuration = 0.7f;        public static float ReanimateDelay = 2.5f;
        public static float PostEruptionGainIgnore = 2f;
        public static float ReanimateFadeDuration = 0.3f;
        public static float ReanimateBuryDepth = 2f;
        // Per Apoptosis percent (0-100). At 100% this is +2.2 scale, 3.2x total.
        public static float SeethingRageScalePerPercent = 0.022f;
        // Wwise TerminusScale game parameter range (default 100, max 400).
        public static float TerminusScaleRtpcMin = 100f;
        public static float TerminusScaleRtpcMax = 400f;
        public static float SeethingRageOverchargeMax = 150f;
        public static float SeethingRageOverchargeDelay = 4f;
        public static float SeethingRageOverchargeDecay = 2.6f;
        // Start bonuses at 0% Apoptosis.
        public static float SeethingRageLowMoveSpeedBonus = 0.15f;
        public static float SeethingRageLowAttackSpeedBonus = 0.10f;
        // Per Apoptosis percent (0-100), added to the start bonus.
        // At 100%: move speed +15% - 40% = -25%, attack speed +10% - 45% = -35%.
        public static float SeethingRageMoveSpeedPerPercent = -0.004f;
        public static float SeethingRageAttackSpeedPerPercent = -0.0045f;
        // Per Apoptosis percent (0-100). At 100% this is 25 armor and +50% damage.
        public static float SeethingRageArmorPerPercent = 0.25f;
        public static float SeethingRageDamagePerPercent = 0.005f;
        public static float SeethingRageHitGain = 1.5f;
        // Overcharged attacks cost a little health. The multiplier applies to
        // every ability's overcharge cost.
        public static float OverchargeSelfDamageFraction = 0.01f;
        public static float OverchargeSelfDamageMultiplier = 3f;
        // Rage: sacrificed health becomes a temporary damage boost.
        public static float RageDamagePerHealth = 12f;
        public static float RageDuration = 2f;
        public static float RageMaxBonus = 2f;
        // Health cost of an overcharged action, by ability type.
        public static float RageCostPrimary = 1f;
        public static float RageCostSecondary = 0.6f;
        public static float RageCostUtility = 1.2f;
        // Extra self-damage at full overcharge (150%).
        public static float OverchargeSelfDamageExtraFraction = 0.04f;
        public static float ApoptosisLevelGainFalloff = 0.05f;
        // Global gain scaler. 0.5 makes reaching 100% twice as hard.
        public static float ApoptosisGainMultiplier = 0.5f;
        public static float DecimationChargeGainMultiplier = 1.5f;
        public static float EruptionOverchargeDamageBonus = 0.5f;
        public static float EruptionOverchargeRadiusBonus = 0.5f;
        public static float EruptionDamageCoefficient = 15f;
        public static float EruptionRadius = 15f;
        public static float EruptionHealFraction = 0.5f;
        public static float EruptionInvulnerability = 2f;

        // Undying talent.
        public static float AxeHealPerHit = 0.02f;
        public static float ComboHealPerHit = 0.03f;
        public static int AxeHealHitsPerSwingCap = 4;
    }
}
