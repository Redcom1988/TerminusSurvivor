namespace TerminusSurvivor.Modules
{
    // Every number in docs/plan.md, in one place. Untested starting values.
    internal static class TerminusTuning
    {
        // Base stats.
        public static float BaseHealth = 160f;
        public static float HealthPerLevel = 44f;
        public static float BaseRegen = 1.5f;
        public static float RegenPerLevel = 0.25f;
        public static float BaseArmor = 20f;
        public static float BaseDamage = 12f;
        public static float DamagePerLevel = 2.2f;
        public static float BaseMoveSpeed = 6.5f;
        public static float BaseJumpPower = 15f;
        // Extra jump power per level. Jump height grows faster than this because height is quadratic in jump power.
        public static float JumpPowerPerLevel = 0.3f;

        // Calamity Charges.
        public static int MaxCharges = 4;
        public static float UndyingArmorPerCharge = 8f;
        // Abyssal Armor shield overlay refresh settings (legacy; overlay is continuous).
        public static float AbyssalArmorFxInterval = 3.2f;
        public static float AbyssalArmorFxLife = 4.2f;
        // Kill stacks: normal kill = 1 stack; elites and bosses give more.
        // Each stack adds this fraction of base health as flat base health,
        // so it scales with health multipliers. 9999 stacks ~= +250% base health.
        public static float UndyingHealthFractionPerKillStack = 0.00025f;
        public static int UndyingEliteKillStacks = 4;
        public static int UndyingBossKillStacks = 12;
        public static int UndyingHealthStackCap = 9999;
        // At stage start, keep this share of stacks gained during the stage.
        public static float UndyingStageStackKeepFraction = 0.5f;
        // Abyssal Energy synergy for Undying (Power Siphon and Oathbound Counter).
        public static float UndyingAbyssalChargeGainMultiplier = 1.5f;
        public static float UndyingAbyssalDrainMultiplier = 0.8f;
        // Each effective held charge adds this much to the Abyssal Energy refill multiplier.
        public static float UndyingAbyssalRefillMultiplierPerCharge = 0.1f;
        public static float AxeChargeFractionPerHit = 0.2f;
        public static int AxeChargeHitsPerSwingCap = 4;
        // Charges past the base cap are worth less armor (diminishing returns).
        public static float ChargeBeyondCapFactor = 0.4f;

        // Model is centered on the body root to match the fitted capsule.
        public static float ModelGroundOffset = 0f;
        public static float FootstepContactHeight = 0.15f;

        // Massacre Axe.
        public static float AxeDamageCoefficient = 3.2f;
        public static float AxeDuration = 1.1f; // wiki swing interval
        public static float AxeGrace = 0.1f;     // small pause between swings
        public static float AxeFeedbackDelay = 0.1f; // fire_01 startup lag
        // The second combo swing is quicker.
        public static float ComboFinisherDurationMultiplier = 0.8f;
        public static float ComboFinisherGraceMultiplier = 0.5f;
        // Rolls the swing VFX about its forward axis (90 makes the disc horizontal).
        public static float SwingVfxRoll = 0f;
        // Torso pitch during swings (1 = the pitch split across spine, neck, head).
        public static float TorsoAimMultiplier = 1f;
        // Primary can be cancelled into Secondary or Special after this time.
        public static float AxeCancelWindowFraction = 0.75f; // share of the swing before Secondary or Special can cancel
        // The swing itself ends at frame 20 of fire_01; the rest is hold and return.
        public static float AxeSwingFraction = 0.6f;
        public static float AxeProcCoefficient = 1f;
        public static float AxeRadius = 6f;
        // Seismic Cleave: third-hit hop slam finisher.
        public static float AxeSlamRadius = 4.5f;
        public static float AxeSlamDamageCoefficient = 4.2f;
        public static float AxeSlamProcCoefficient = 1f;
        public static float AxeSlamHopDistance = 4.5f;
        public static float AxeSlamHopHeight = 2.75f;
        // Shared downward kick when Shatterfall or Seismic Cleave reaches its apex.
        public static float AxeSlamDownImpulse = 8f;
        public static float AxeSlamWindupDuration = 0.10f;
        public static float AxeSlamAirDuration = 0.48f;
        public static float AxeSlamRecoveryDuration = 0.45f;
        public static float AxeSlamSlowDuration = 2f;
        // Heavy slam: more fall speed adds damage and blast radius.
        public static float AxeSlamSpeedDamageCoefficient = 0.3f;
        public static float AxeSlamRadiusPerSpeed = 0.015f;
        public static float AxeSlamMaxRadiusScale = 2.5f;
        // Seismic Cleave swings are 15% faster than the default axe swings.
        public static float SeismicCleaveSwingDurationMultiplier = 0.85f;
        // Hit reach is a sphere of AxeRadius around the aim origin, cut to
        // the front half by the aim direction. The rounded front is generous
        // near the body and above/below, so close and vertical targets are
        // easier to hit. The swing VFX is the visual guide, not the hit test.
        // (No extra angle tuning: the front half-space is the widest cone.)
        public static float FleetingRadius = 20f;
        // Grounding reaches upward this far (scaled by size) and pulls for this long.
        public static float FleetingHeight = 36f;
        public static float FleetingBottomOffset = -4f;
        public static float GroundingDuration = 5f;
        public static float GroundingAcceleration = 50f;
        public static float GroundingNormalDownSpeed = 45f;
        public static float GroundingBossDownSpeed = 22f;
        // Fleeting converts external attack speed bonuses (items, buffs, other mods)
        // into damage at this rate. Undying and Seething Rage attack speed stays real.
        public static float FleetingAttackSpeedToDamageFraction = 0.66f;

        // Camera pivot lift above the vanilla Commando pivot. With the model
        // centered on the body root, this puts the crosshair just above his head.
        public static float CameraPivotLift = 1.6f;
        // Extra jump power per +1.0 of RangeScaleFactor above 1.
        public static float JumpPowerScalePerSize = 0.25f;

        // Calamity Blast.
        public static float BlastDamageCoefficient = 2.0f;
        public static float BlastProcCoefficient = 0.7f;
        public static float DecimationTracerProcCoefficient = 0.4f;
        public static float DecimationBlastHealFraction = 0.012f;
        public static float BlastHealFraction = 0.012f;
        public static float BlastCooldown = 2.5f;
        public static float BlastSpeed = 400f;
        public static float BlastShakeAmplitude = 0.25f;
        public static float BlastTracerSpeed = 2000f;
        public static float BlastShotInterval = 0.08f;
        // Shot interval floor: high attack speed cannot fire faster than this.
        public static float BlastMinShotInterval = 0.035f;
        // Effective attack speed floor for the shot interval, so slow debuffs cannot drag it below this.
        public static float BlastMinAttackSpeed = 0.75f;
        public static float DecimationStagger = 0.04f;
        public static int BlastBaseTracers = 1;
        // Decimation: one orb per shot, but charge capacity and gain are doubled
        // and the Secondary gets a second base stock.
        public static int DecimationTracersPerShot = 2;
        public static float DecimationBlastDamageCoefficient = 1f;
        public static int DecimationBaseStockCount = 2;
        public static float DecimationChargeCapacityMultiplier = 2f;
        // Bonus Secondary stock from items (Backup Magazine etc.) is also doubled.
        public static float DecimationStockIncreaseMultiplier = 2f;
        public static float DecimationProjectileForwardOffset = 0.8f;
        // Sphere-cast radius for the hitscan projectile (forgiving hitbox).
        public static float BlastHitRadius = 0.9f;
        public static float BlastRadius = 2f;
        public static float DecimationBlastRadius = 4f;
        public static float DecimationProjectileSpeed = 180f;
        public static float DecimationProjectileLifetime = 2.5f;
        // Calamity Supernova (alternate Secondary): one big AoE projectile.
        // It spends all stored charges; each charge adds damage and radius.
        public static float SupernovaDamageCoefficient = 1.8f;
        public static float SupernovaDamagePerCharge = 0.9f;
        public static float SupernovaBaseRadius = 3.5f;
        public static float SupernovaRadiusPerCharge = 1.2f;
        public static float SupernovaProcCoefficient = 0.7f;
        public static float SupernovaCooldown = 2.5f;
        public static float SupernovaProjectileSpeed = 150f;
        public static float SupernovaProjectileLifetime = 2.5f;
        public static float SupernovaHomingTurnRate = 15f;
        public static float SupernovaChargeGhostScalePerCharge = 0.08f;
        // Decimation also makes Supernova fire two weaker orbs, staggered.
        public static int SupernovaDecimationProjectiles = 2;
        public static float SupernovaDecimationProjectileScale = 0.85f;
        public static float SupernovaDecimationStagger = 0.04f;
        // Abyssal Energy refunded as a fraction of max energy on a blast hit.
        public static float BlastMeterRefundFraction = 0.08f;
        public static float BlastSupernovaMeterRefundFraction = 0.03f;
        // Every other ability hit refunds a smaller fraction of max energy.
        public static float AbyssalEnergyHitRefundFraction = 0.02f;

        // Shatterfall: start Apex at 75% of the rising height, then hold it
        // through the last 25% of the climb. At vertical speed 0, switch to Slam.
        // Height fraction f maps to vertical speed v = v0 * sqrt(1 - f).
        public static float ShatterfallApexStartHeightFraction = 0.75f;
        public static float ShatterfallDamageCoefficient = 5f;
        // Heavy-style speed scaling (Loader charged fist uses speed * 0.3 * damage).
        // No damage cap: faster falls add this much damage coefficient per m/s.
        public static float ShatterfallSpeedDamageCoefficient = 0.15f;
        // Slam radius grows with vertical impact speed, up to ShatterfallMaxRadiusScale.
        public static float ShatterfallRadiusPerSpeed = 0.0075f;
        public static float ShatterfallMaxRadiusScale = 2.5f;
        // Default slam: small body AoE plus a forward fault line.
        public static float ShatterfallImpactRadius = 4f;
        // Crush slam: one big AoE, no fault line.
        public static float CrushRadius = 12f;
        // Crush gives up the fault line, so its slam and shockwaves hit harder.
        public static float CrushDamageMultiplier = 1f;
        public static float CrushShockwaveProcCoefficient = 0.7f;
        public static float CrushCooldownPerKill = 0.75f;
        public static float CrushCooldownPerHit = 0.2f;
        public static float CrushLaunchForce = 900f;
        public static float CrushWeakenDuration = 6f;
        public static float ShatterfallRecovery = 0.25f;
        public static float ShatterfallForwardFactor = 0.845f;
        // Default leap height boost (half of the old 1.6x sprint benefit).
        public static float ShatterfallHeightFactor = 1.3f;
        // Leap reach scales with move speed and leap height with jump power,
        // relative to Terminus base stats, capped at these multipliers.
        public static float ShatterfallMaxSpeedScale = 2f;
        public static float ShatterfallMaxJumpScale = 2f;
        public static float ShatterfallMomentumCarry = 0.25f;
        public static float ShatterfallMaxHorizontalSpeed = 40f;
        public static float ShatterfallCooldown = 10f;
        // Fault-line VFX is cut short so TitanFistEffect does not linger.
        public static float FaultLineVfxLifetime = 1.5f;
        public static float ShatterfallLeapDuration = 0.45f;
        public static float CrushStun = 1.5f;

        // Power Siphon. Abyssal Energy is stored in meter points (0-100).
        public static float SiphonMaxPoints = 100f;
        public static float SiphonDrainPerSecond = 20f;
        public static float SiphonRefillPerSecond = 7.5f;
        // Extra Special stock (Lysate Cell and similar) also speeds the refill.
        public static float SiphonRefillMultiplierPerStock = 0.25f;
        public static float SiphonVfxScaleMultiplier = 2.25f;
        // Visual-only offsets from the absorb origin, in metres at scale 1.
        public static float SiphonVfxForwardOffset = 2f;
        public static float SiphonVfxSideOffset = 0.8f;
        public static float SiphonVfxVerticalOffset = -0.9f;
        // Size at which the Siphon VFX is considered 1:1.
        public static float SiphonVfxReferenceScale = 3.2f;
        // Delay before passive Abyssal Energy recharge starts after an energy skill ends.
        public static float SiphonRefillDelay = 0.5f;
        public static float SiphonMinToRaisePoints = 20f;
        public static float SiphonAbsorbRadius = 6f;
        public static float SiphonConeHalfAngle = 50f;
        public static float SiphonActivationPushRadius = 3.5f;
        public static float SiphonActivationPushForce = 900f;
        public static float SiphonChargeThresholdFraction = 0.1f;
        // Absorbed damage converts to pips at this rate (1 = full conversion).
        public static float SiphonChargeGainMultiplier = 1f;
        public static float SiphonGrantInterval = 0.5f;
        // Undying Oath is gone. Oathbound Counter (Oath) is the alternate
        // Special and uses Abyssal Energy. Hold to kneel, 20/s drain.
        public static float UndyingOathMinDuration = 0.5f;
        public static float UndyingOathMaxDuration = 5f;
        public static float UndyingOathRewardInterval = 1f;
        public static float UndyingOathHealPerInterval = 0.1f;
        public static float UndyingOathChargeFractionPerInterval = 0.5f;
        public static float UndyingOathDamageReduction = 0.5f;
        // Channel protection drops as thresholds are reached, so pushing to
        // higher Oath stacks is riskier.
        public static float UndyingOathChannelDamageReductionLossPerThreshold = 0.08f;
        public static float UndyingOathMinChannelDamageReduction = 0.10f;
        // Lingering Oath per completed second: damage and damage reduction.
        // Duration scales from min at 1 tick to max at full hold; kills extend it.
        public static float UndyingOathMinBuffDuration = 4f;
        public static float UndyingOathMaxBuffDuration = 10f;
        public static float UndyingOathKillBuffExtension = 1f;
        public static float UndyingOathDamageBonusPerStack = 0.08f;
        public static float UndyingOathDamageReductionPerStack = 0.05f;
        public static int UndyingOathMaxStacks = 5;
        // Oathbound Counter: hits during the kneel strike back and add a stack.
        public static float UndyingOathBarrierPerInterval = 0.08f;
        public static float UndyingOathCounterRadius = 4f;
        public static float UndyingOathCounterBaseDamageCoefficient = 1.5f;
        public static float UndyingOathCounterDamagePerStack = 0.25f;
        public static float UndyingOathCounterCooldown = 0.4f;
        public static float UndyingOathCounterProcCoefficient = 0.5f;
        public static float UndyingOathCounterForce = 500f;
        // At max Oath stacks, rising without Crush sends a larger slam.
        public static float UndyingOathMaxStackRiseRadius = 8f;
        public static float UndyingOathMaxStackRiseDamageCoefficient = 3.5f;
        // Crush Oath thresholds: each tick deals more damage and adds shockwaves.
        public static float UndyingOathCrushTickDamageGrowth = 0.5f;
        public static float UndyingOathPulseRadius = 6f;
        public static float UndyingOathPulseGroundDuration = 1.5f;
        public static float UndyingOathCrushDamageCoefficient = 3f;
        public static float UndyingOathCrushProcCoefficient = 0.7f;

        // Boulder Roll: alternate Utility. Roll as a rock boulder and damage
        // enemies on contact based on current speed.
        public static float BoulderCooldown = 8f;
        public static float BoulderStartSpeed = 12f;
        public static float BoulderMaxSpeed = 28f;
        public static float BoulderAcceleration = 8f;
        public static float BoulderTurnRate = 110f;
        public static float BoulderMaxDuration = 2.5f;
        public static float BoulderMinDuration = 0.35f;
        public static float BoulderRecovery = 0.25f;
        public static float BoulderDamageCoefficient = 2.5f;
        public static float BoulderDamagePerSpeed = 0.12f;
        public static float BoulderProcCoefficient = 1f;
        public static float BoulderHitRadius = 2.2f;
        public static float BoulderVisualDiameter = 5f;
        public static float BoulderKnockbackForce = 400f;
        // Crush turns the end of the roll into a Crush slam.
        public static float BoulderCrushSlamMultiplier = 1.5f;

        // Rift Step: alternate Utility. Mark a ground node, disassemble,
        // teleport, and reassemble there.
        public static float AbyssalRiftCooldown = 8f;
        public static float AbyssalRiftMaxPlaceDuration = 5f;
        public static float AbyssalRiftRange = 60f;
        public static float AbyssalRiftCrushRangeMultiplier = 1.5f;
        public static float AbyssalRiftDisassembleDuration = 0.9f;
        public static float AbyssalRiftReassembleDuration = 1.1f;
        public static float AbyssalRiftReassembleDelay = 0.2f;
        // Hidden travel time: the body moves quickly to the node so the camera
        // pans there instead of snapping in one frame.
        public static float AbyssalRiftTravelDuration = 0.28f;
        public static float AbyssalRiftDamageCoefficient = 4f;
        public static float AbyssalRiftProcCoefficient = 1f;
        public static float AbyssalRiftSlowDuration = 3f;
        public static float AbyssalRiftRadius = 8f;
        public static float AbyssalRiftCrushDamageCoefficient = 5f;
        public static float AbyssalRiftEmpoweredEchoFraction = 0.6f;
        public static float AbyssalRiftEchoPullForce = 500f;
        public static float AbyssalRiftGroundClearance = 0.35f;

        // Abyssal Ritual and Abyssal Empowering (alternate Special).
        public static float AbyssalRitualDuration = 2.5f;
        public static float AbyssalRitualCooldown = 8f;
        public static float AbyssalRitualDamageReduction = 0.7f;
        public static float AbyssalRitualPulseInterval = 0.55f;
        // After the kneel ends, the kneel protection lingers and fades over this time.
        public static float AbyssalRitualLingerDuration = 2f;
        // Finishing the ritual pushes nearby enemies back so the rise is safe.
        public static float AbyssalRitualRisePushRadius = 8f;
        public static float AbyssalRitualRisePushForce = 1400f;
        public static float AbyssalRitualRisePushUpForce = 400f;
        // Slow aim turning while kneeling so the channel is less rigid.
        public static float AbyssalRitualTurnSpeed = 240f;
        // Ending Abyssal Empowering is a risky channel, then a smaller version
        // of the Reanimate eruption.
        public static float AbyssalDismissalExplosionDamageCoefficient = 5f;
        public static float AbyssalDismissalExplosionRadius = 7f;
        public static float AbyssalDismissalExplosionEffectScale = 0.7f;
        // How long the automatic reviving burst of Abyssal Empowering lasts.
        // Dismissal explosion grows with time spent empowered.
        public static float AbyssalDismissalExplosionDurationRampSeconds = 30f;
        public static float AbyssalDismissalExplosionDurationMaxBonus = 0.5f;
        public static float AbyssalEmpoweringDrainPerSecond = 7f;
        public static float AbyssalEmpoweringEnergyGainMultiplier = 1.5f;
        // Base move speed bonus while Abyssal Empowering is active, from any source.
        public static float AbyssalEmpoweringMoveSpeedBonus = 0.2f;
        // Abyssal bonus effects (beam, burst, rupture, echoes) also refund
        // part of the normal hit energy and charge, per enemy hit.
        public static float AbyssalEmpoweredExtraRefundMultiplier = 0.5f;
        public static float AbyssalEmpoweredExtraChargeMultiplier = 0.5f;
        public static int AbyssalEmpoweredExtraChargeHitCap = 4;
        // Abyssal Overcharge: smaller purple bar left of Abyssal Energy. It
        // fills only from energy restored while energy is already full and not
        // empowered. At full, it grants a short temporary Abyssal Empowering
        // that drains the bar and ends without a ritual explosion.
        public static float AbyssalOverchargeMax = 100f;
        public static float AbyssalOverchargeGainMultiplier = 0.25f;
        public static float AbyssalOverchargeDrainPerSecond = 12f;
        // Abyssal Ritual spends the purple bar at 25%+ for extra bonuses.
        // Bonuses scale linearly from the 25% value to the 100% value.
        public static float AbyssalRitualOverchargeMinFraction = 0.25f;
        public static float AbyssalRitualOverchargeMinDamageBonus = 0.08f;
        public static float AbyssalRitualOverchargeMaxDamageBonus = 0.32f;
        public static float AbyssalRitualOverchargeMinMoveSpeedBonus = 0.10f;
        public static float AbyssalRitualOverchargeMaxMoveSpeedBonus = 0.40f;
        // At full Overcharge, Ritual Boons also lower Abyssal Energy drain by
        // this fraction. Scales linearly from 0 at the 25% threshold.
        public static float AbyssalRitualOverchargeMaxDrainReduction = 0.3f;
        // Once energy is empty, true damage ramps until healing cannot keep up.
        public static float AbyssalEmpoweringCurseBaseFractionPerSecond = 0.02f;
        public static float AbyssalEmpoweringCurseRampPerSecond = 0.015f;
        public static float AbyssalEmpoweringCurseTickInterval = 0.5f;
        // Abyssal Empowering effects.
        public static float AbyssalAxeBeamDamageCoefficient = 2.5f;
        public static float AbyssalSeismicCleaveBeamDamageCoefficient = 2.2f;
        public static float AbyssalAxeBeamSpeed = 160f;
        // Abyssal beams start on the crosshair ray, at a point this far in
        // front of Terminus (scaled by body size).
        public static float AbyssalBeamForwardOffset = 0.8f;
        public static float AbyssalSecondSlamDamageFraction = 0.5f;
        public static float AbyssalFaultLineRepeatDamageFraction = 0.5f;
        public static float AbyssalAftershockRadiusMultiplier = 1.15f;
        public static float AbyssalSecondaryBurstRadius = 4f;
        public static float AbyssalSecondaryBurstDamageCoefficient = 1.5f;
        public static float AbyssalSecondaryBurstProcCoefficient = 0.5f;
        // Abyssal Calamity Blast rupture: different from Calamity Bullet burst.
        public static float AbyssalSupernovaRuptureDamageFraction = 0.6f;
        public static float AbyssalSupernovaRuptureRadiusMultiplier = 1.35f;
        public static float AbyssalSupernovaRuptureProcCoefficient = 0.6f;
        public static float AbyssalSupernovaRupturePullForce = 600f;
        public static float AbyssalSupernovaRuptureSlowDuration = 3f;

        // Siphon taunt: enemies in front are forced to attack Terminus.
        public static float SiphonTauntRadius = 20f;
        public static float SiphonTauntHalfAngle = 75f;
        public static float SiphonTauntDuration = 0.6f;
        public static float SiphonTauntInterval = 0.25f;

        // Reanimate.
        // Base Apoptosis per hit for every talent. Seething Rage doubles this.
        public static float ApoptosisHitGain = 0.65f;
        // Base kill gain (normal enemy), lessened so hits matter more.
        public static float ApoptosisKillGain = 2f;
        public static float ApoptosisEliteKillMultiplier = 3f;
        public static float ApoptosisBossKillMultiplier = 10f;
        // Recent Terminus damage within this window counts as an assist on death.
        public static float ApoptosisAssistWindow = 10f;
        // Real clip lengths at 30 fps: assemble 54 frames, charge 21.
        public static float ReanimateAssembleDuration = 1.8f;
        public static float ReanimateChargeDuration = 0.7f;
        public static float ReanimateDelay = 2f;
        public static float PostEruptionGainIgnore = 2f;
        public static float ReanimateFadeDuration = 0.3f;
        public static float ReanimateBuryDepth = 2f;
        // Per Apoptosis percent (0-100). At 100% this is +1.0 body scale (2.0x); with the 30% larger base model the physical max is unchanged.
        public static float SeethingRageScalePerPercent = 0.010f;
        // Wwise TerminusScale game parameter range (default 100, max 400).
        public static float TerminusScaleRtpcMin = 100f;
        public static float TerminusScaleRtpcMax = 400f;
        // Start bonuses at 0% Apoptosis.
        // Per Apoptosis percent (0-100). At 100%: -20% move speed, -25% attack speed.
        public static float SeethingRageMoveSpeedPerPercent = -0.0015f;
        public static float SeethingRageAttackSpeedPerPercent = -0.002f;
        // Per Apoptosis percent (0-100). At 100% this is 30 armor and +40% damage.
        public static float SeethingRageArmorPerPercent = 0.30f;
        public static float SeethingRageDamagePerPercent = 0.004f;
        // Seething Rage raises Apoptosis hit gain to double the base value.
        public static float SeethingRageHitGainMultiplier = 2f;
        // Overcharged attacks cost a little health. The multiplier applies to
        // every ability's overcharge cost.
        public static float OverchargeSelfDamageFraction = 0.01f;
        public static float OverchargeSelfDamageMultiplier = 2.5f;
        // Rage: each full-health fraction sacrificed adds this damage bonus
        // fraction, capped at RageMaxDamageBonusFraction (2 = +200%).
        public static float RageDamageBonusPerFullHealthFraction = 12f;
        public static float RageDuration = 2f;
        public static float RageMaxDamageBonusFraction = 2f;
        // Health cost of an overcharged action, by ability type.
        public static float RageCostPrimary = 1f;
        public static float RageCostSecondary = 0.6f;
        public static float RageCostUtility = 1.2f;
        // Extra self-damage at full overcharge (150%).
        public static float ApoptosisLevelGainFalloff = 0.1f;
        // Global gain scaler. 0.5 makes reaching 100% twice as hard.
        public static float ApoptosisGainMultiplier = 0.5f;
        // Decimation: flat Calamity Charge gain multiplier.
        public static float DecimationChargeGainMultiplier = 2f;
        public static float EruptionDamageCoefficient = 15f;
        public static float EruptionRadius = 15f;
        // Apoptosis points per enemy hit by the eruption, with Seething Rage.
        public static float EruptionApoptosisGainPerHit = 0.5f;
        public static float EruptionHealFraction = 0.5f;
        public static float EruptionInvulnerability = 2f;

        // Undying talent.
        // Axe hit heals. Seismic Cleave swings heal less than half of a normal
        // Massacre Axe hit; its leap slam heals double the normal axe heal.
        public static float AxeHealFractionPerHit = 0.015f;
        public static float ComboHealFractionPerHit = 0.025f;
        public static float SeismicCleaveSwingHealFractionPerHit = 0.005f;
        public static float AxeSlamHealFractionPerHit = 0.03f;
        public static int AxeHealHitsPerSwingCap = 4;
    }
}
