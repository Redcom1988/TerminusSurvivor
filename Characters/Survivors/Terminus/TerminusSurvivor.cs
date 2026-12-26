using KinematicCharacterController;
using R2API;
using RoR2;
using RoR2.Skills;
using TerminusSurvivor.Components;
using InterruptPriority = EntityStates.InterruptPriority;
using TerminusSurvivor.Modules;
using TerminusSurvivor.SkillStates;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace TerminusSurvivor.Survivors.Terminus
{
    public class TerminusSurvivor
    {
        public const float ModelScale = 2.3f * TerminusSeethingRage.BaseSizeMultiplier;
        public const string BodyName = "TerminusBody";
        public const string DisplayName = "TerminusDisplay";
        public const string TokenPrefix = TerminusSurvivorPlugin.DEVELOPER_PREFIX + "_TERMINUS_";

        public static TerminusSurvivor instance;

        public GameObject bodyPrefab;
        public GameObject displayPrefab;
        public SurvivorDef survivorDef;
        public CharacterBody prefabCharacterBody;
        public AssetBundle assetBundle;

        public SkillDef MassacreAxeDef;
        public SkillDef SeismicCleaveDef;
        public SkillDef CalamityBlastDef;
        public SkillDef CalamitySupernovaDef;
        public SkillDef ShatterfallDef;
        public SkillDef RiftStepDef;
        public SkillDef AbyssalRitualDef;
        public SkillDef PowerSiphonDef;

        public SkillDef UndyingDef;
        public SkillDef CrushDef;
        public SkillDef DecimationDef;
        public SkillDef SeethingRageDef;

        public void Initialize()
        {
            instance = this;
            RegisterLanguage();
            RegisterStates();
            Modules.TerminusUnlockables.Init();
            CreatePlaceholderBody();
            AttachBundledModel();
            InitializeEntityStateMachines();
            InitializeSkills();
            CreateDisplay();
            InitializeCharacterMaster();
            RegisterSurvivor();
        }

        void RegisterLanguage()
        {
            Modules.Language.Add(TokenPrefix + "NAME", "Terminus");
            Modules.Language.Add(TokenPrefix + "SUBTITLE", "Undead Juggernaut");
            Modules.Language.Add(TokenPrefix + "DESCRIPTION",
                "Terminus is a heavy undead bruiser who keeps moving forward. " +
                "His axe clears crowds, his blast handles distant targets, and " +
                "<style=cIsUtility>Calamity Charges</style> reward mixing the two." +
                "<style=cSub>\r\n\r\n" +
                "< ! > Reanimate: kills build Apoptosis. At full, lethal damage makes him collapse, erupt, and rise.\r\n\r\n" +
                "< ! > Massacre Axe: wide axe swings that build Calamity Charges.\r\n\r\n" +
                "< ! > Calamity Bullet: spend charges for extra shots.\r\n\r\n" +
                "< ! > Shatterfall: leap and slam.\r\n\r\n" +
                "< ! > Power Siphon: absorb attacks to build charges.</style>");
            Modules.Language.Add(TokenPrefix + "OUTRO_FLAVOR", "Death is only a delay.");
            Modules.Language.Add(TokenPrefix + "OUTRO_FAILURE", "The juggernaut falls.");
            Modules.Language.Add(TokenPrefix + "SKIN_DEFAULT", "Default");
            Modules.Language.Add(TokenPrefix + "SKIN_ABOMINABLE", "Abominable");
            Modules.Language.Add(TokenPrefix + "UNLOCK_SURVIVOR_NAME", "Terminus");
            Modules.Language.Add(TokenPrefix + "UNLOCK_ABOMINABLE_NAME", "Abominable Terminus");
            Modules.Language.Add("ACHIEVEMENT_" + Modules.TerminusUnlockables.SurvivorAchievementIdentifier.ToUpperInvariant() + "_NAME",
                "The Juggernaut Arrives");
            Modules.Language.Add("ACHIEVEMENT_" + Modules.TerminusUnlockables.SurvivorAchievementIdentifier.ToUpperInvariant() + "_DESCRIPTION",
                "Reach stage 3.");
            Modules.Language.Add("ACHIEVEMENT_" + Modules.TerminusUnlockables.AbominableAchievementIdentifier.ToUpperInvariant() + "_NAME",
                "Abominable");
            Modules.Language.Add("ACHIEVEMENT_" + Modules.TerminusUnlockables.AbominableAchievementIdentifier.ToUpperInvariant() + "_DESCRIPTION",
                "Complete a run as Terminus on Monsoon or higher, Inferno, or Eclipse.");

            Modules.Language.Add(TokenPrefix + "PASSIVE_NAME", "Reanimate");
            Modules.Language.Add(TokenPrefix + "PASSIVE_DESCRIPTION",
                $"Hits, kills, and assists build <style=cIsUtility>Apoptosis</style>. " +
                $"Each hit adds <style=cIsUtility>{Number(TerminusTuning.ApoptosisHitGain)}</style> raw " +
                $"(<style=cIsUtility>Seething Rage</style> doubles this). Kills give " +
                $"<style=cIsUtility>{Number(TerminusTuning.ApoptosisKillGain)}</style> for normal enemies, " +
                $"<style=cIsUtility>{Number(TerminusTuning.ApoptosisKillGain * TerminusTuning.ApoptosisEliteKillMultiplier)}</style> for elites, " +
                $"and <style=cIsUtility>{Number(TerminusTuning.ApoptosisKillGain * TerminusTuning.ApoptosisBossKillMultiplier)}</style> for bosses. " +
                $"At 100%, lethal damage makes you collapse, then erupt for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.EruptionDamageCoefficient)} damage</style> in " +
                $"{Number(TerminusTuning.EruptionRadius)}m and revive at " +
                $"<style=cIsHealing>{Percent(TerminusTuning.EruptionHealFraction)} health</style>. " +
                "This revive ignores healing reduction. Restoring Abyssal Energy while already full and not empowered fills the purple " +
                "<style=cIsUtility>Abyssal Overcharge</style> bar. A full bar triggers <style=cIsUtility>Abyssal Empowering</style>; " +
                "<style=cIsUtility>Abyssal Ritual</style> instead spends the bar on <style=cIsUtility>Ritual Boons</style>.");

            Modules.Language.Add(TokenPrefix + "KEYWORD_APOPTOSIS",
                "<style=cKeywordName>Apoptosis</style><style=cSub>Fills from hits, kills, and assists for every talent. " +
                $"Seething Rage doubles hit gain. Each level adds {Percent(TerminusTuning.ApoptosisLevelGainFalloff)} falloff to all gain. " +
                "At 100%, the next lethal hit triggers Reanimate.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_RAGE",
                "<style=cKeywordName>Rage</style><style=cSub>At 100% Apoptosis, abilities sacrifice health " +
                $"for extra damage for {Number(TerminusTuning.RageDuration)}s. The sacrifice cannot kill you.</style>");
            Modules.Language.Add(TokenPrefix + "PRIMARY_NAME", "Massacre Axe");
            Modules.Language.Add(TokenPrefix + "PRIMARY_DESCRIPTION",
                $"<style=cIsDamage>Fleeting</style>. Swing your axe for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AxeDamageCoefficient)} damage</style> in a " +
                $"{Number(TerminusTuning.AxeRadius)}m arc, <style=cIsUtility>grounding</style> nearby enemies. " +
                $"Each enemy hit builds <style=cIsUtility>Calamity Charges</style> and heals " +
                $"<style=cIsHealing>{Percent(TerminusTuning.AxeHealFractionPerHit)} max health</style>. " +
                "The finisher swing is faster and heals more.");
            Modules.Language.Add(TokenPrefix + "CLEAVE_NAME", "Seismic Cleave");
            Modules.Language.Add(TokenPrefix + "CLEAVE_DESCRIPTION",
                $"<style=cIsDamage>Fleeting</style>. Swing your axe sideways for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AxeDamageCoefficient)} damage</style>, then a " +
                $"<style=cIsUtility>Heavy</style> leap slam for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AxeSlamDamageCoefficient)} damage</style> in a " +
                $"<style=cIsDamage>{Number(TerminusTuning.AxeSlamRadius)}m</style> area, " +
                "<style=cIsUtility>grounding</style> nearby enemies. Each hit builds " +
                "<style=cIsUtility>Calamity Charges</style>. Each swing heals " +
                $"<style=cIsHealing>{Percent(TerminusTuning.SeismicCleaveSwingHealFractionPerHit)} max health</style>; " +
                "the slam heals " +
                $"<style=cIsHealing>{Percent(TerminusTuning.AxeSlamHealFractionPerHit)} max health</style>.");
            Modules.Language.Add(TokenPrefix + "KEYWORD_FLEETING",
                $"<style=cKeywordName>Fleeting</style><style=cSub><style=cIsDamage>Attack speed</style> increases " +
                $"<style=cIsDamage>skill damage</style> instead, at " +
                $"<style=cIsDamage>{Percent(TerminusTuning.FleetingAttackSpeedToDamageFraction)}</style> effectiveness.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_GROUNDING",
                $"<style=cKeywordName>Grounding</style><style=cSub>Drags enemies toward the ground for " +
                $"{Number(TerminusTuning.GroundingDuration)}s. Bosses are pulled down more slowly.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_HEAVY",
                "<style=cKeywordName>Heavy</style><style=cSub>The skill deals more damage and has a bigger radius based on vertical speed.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_SIPHON",
                "<style=cKeywordName>Abyssal Energy</style><style=cSub>Resource used for Power Siphon and drained at " +
                $"{Number(TerminusTuning.AbyssalEmpoweringDrainPerSecond)}/s while Abyssal Empowering is active. " +
                $"Ability hits restore {Percent(TerminusTuning.AbyssalEnergyHitRefundFraction)} of max energy. " +
                "Special stock increases capacity and recharge.</style>");

            Modules.Language.Add(TokenPrefix + "SECONDARY_NAME", "Calamity Bullet");
            Modules.Language.Add(TokenPrefix + "SECONDARY_DESCRIPTION",
                $"Fire a <style=cIsDamage>{Percent(TerminusTuning.BlastDamageCoefficient)} damage</style> hitscan blast. " +
                "Fires one extra shot per <style=cIsUtility>Calamity Charge</style>. Direct hits heal " +
                $"<style=cIsHealing>{Percent(TerminusTuning.BlastHealFraction)} max health</style> and restore " +
                $"{Percent(TerminusTuning.BlastMeterRefundFraction)} max <style=cIsUtility>Abyssal Energy</style>.");
            Modules.Language.Add(TokenPrefix + "SUPERNOVA_NAME", "Calamity Blast");
            Modules.Language.Add(TokenPrefix + "SUPERNOVA_DESCRIPTION",
                $"Fire a mass of calamity that explodes in a <style=cIsDamage>{Number(TerminusTuning.SupernovaBaseRadius)}m</style> area for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.SupernovaDamageCoefficient)} damage</style>. Spends all " +
                "<style=cIsUtility>Calamity Charges</style>, adding " +
                $"<style=cIsDamage>{Percent(TerminusTuning.SupernovaDamagePerCharge)} damage</style> and " +
                $"<style=cIsDamage>{Number(TerminusTuning.SupernovaRadiusPerCharge)}m</style> radius per charge. " +
                $"Enemy hits restore <style=cIsUtility>{Percent(TerminusTuning.BlastSupernovaMeterRefundFraction)} max Abyssal Energy</style> each.");

            Modules.Language.Add(TokenPrefix + "UTILITY_NAME", "Shatterfall");
            Modules.Language.Add(TokenPrefix + "UTILITY_DESCRIPTION",
                $"<style=cIsUtility>Heavy</style>. Leap and slam, creating a faultline that " +
                "<style=cIsUtility>grounds</style> nearby enemies and deals " +
                $"<style=cIsDamage>{Percent(TerminusTuning.ShatterfallDamageCoefficient)} damage</style>. " +
                "Enemies hit are <style=cIsHealth>slowed</style>.");

            Modules.Language.Add(TokenPrefix + "RIFT_NAME", "Rift Step");
            Modules.Language.Add(TokenPrefix + "RIFT_DESCRIPTION",
                $"Mark a ground node within <style=cIsUtility>{Number(TerminusTuning.AbyssalRiftRange)}m</style>. " +
                "Disassemble into nature and reassemble at the marked area, dealing " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalRiftDamageCoefficient)} damage</style> in an " +
                $"<style=cIsDamage>{Number(TerminusTuning.AbyssalRiftRadius)}m</style> area. " +
                $"Enemies hit are <style=cIsUtility>grounded</style> and <style=cIsHealth>slowed</style> for {Number(TerminusTuning.AbyssalRiftSlowDuration)}s.");

            Modules.Language.Add(TokenPrefix + "RITUAL_NAME", "Abyssal Ritual");
            Modules.Language.Add(TokenPrefix + "RITUAL_DESCRIPTION",
                $"Kneel for <style=cIsUtility>{Number(TerminusTuning.AbyssalRitualDuration)}s</style> pledging allegiance to the abyss. " +
                "Unable to move, attack, be stunned, or knocked back, but take " +
                $"<style=cIsHealth>{Percent(1f - TerminusTuning.AbyssalRitualDamageReduction)} less damage</style> during it. " +
                $"Upon rising, the protection lingers for <style=cIsHealth>{Number(TerminusTuning.AbyssalRitualLingerDuration)}s</style>, " +
                "nearby enemies are pushed back, and you temporarily tap into the abyssal power, " +
                "<style=cIsUtility>empowering</style> your other abilities in exchange for " +
                $"<style=cIsUtility>Abyssal Energy</style> drain or health loss if energy is empty. " +
                "Reactivating while empowered triggers an AOE explosion dealing " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalDismissalExplosionDamageCoefficient)} damage</style>.");
            string abyssalOverchargeKeyword =
                "<style=cKeywordName>Abyssal Overcharge</style><style=cSub>Restoring <style=cIsUtility>Abyssal Energy</style> while already full and not empowered fills the purple bar. " +
                $"A full bar grants <style=cIsUtility>Abyssal Empowering</style> for " +
                $"{Number(TerminusTuning.AbyssalOverchargeMax / TerminusTuning.AbyssalOverchargeDrainPerSecond)}s, drains the bar by " +
                $"{Number(TerminusTuning.AbyssalOverchargeDrainPerSecond)}%/s, and ends normally without a ritual explosion. " +
                $"<style=cIsUtility>Abyssal Ritual</style> does not auto-trigger from the bar; it spends " +
                $"{Percent(TerminusTuning.AbyssalRitualOverchargeMinFraction)}+ of the bar for <style=cIsUtility>Ritual Boons</style>. " +
                "Partial overcharge is saved on the master.</style>";
            string abyssalEmpoweringKeyword =
                "<style=cKeywordName>Abyssal Empowering</style><style=cSub>Move speed +" +
                $"{Percent(TerminusTuning.AbyssalEmpoweringMoveSpeedBonus)}. Ability healing is sealed. " +
                $"Ability hits restore {Percent(TerminusTuning.AbyssalEmpoweringEnergyGainMultiplier - 1f)} more <style=cIsUtility>Abyssal Energy</style>. " +
                $"Constantly drains {Number(TerminusTuning.AbyssalEmpoweringDrainPerSecond)} energy/s; at 0, " +
                "ramping damage eats health and shields until healing cannot keep up. " +
                "While active, <style=cIsUtility>Abyssal Overcharge</style> cannot fill. " +
                "<style=cIsUtility>Abyssal Ritual</style> does not auto-trigger from the purple bar.</style>";
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_OVERCHARGE", abyssalOverchargeKeyword);
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_EMPOWERING", abyssalEmpoweringKeyword);
            // PassiveSkill has one keyword slot, so the Reanimate passive shows both blocks.
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_PASSIVE",
                abyssalOverchargeKeyword + "\n" + abyssalEmpoweringKeyword);
            Modules.Language.Add(TokenPrefix + "KEYWORD_RITUAL_BOONS",
                "<style=cKeywordName>Ritual Boons</style><style=cSub>Finishing <style=cIsUtility>Abyssal Ritual</style> with " +
                $"{Percent(TerminusTuning.AbyssalRitualOverchargeMinFraction)}+ <style=cIsUtility>Abyssal Overcharge</style> " +
                "consumes the whole purple bar and grants bonuses for that empowered window. " +
                $"{Percent(TerminusTuning.AbyssalRitualOverchargeMinFraction)} gives " +
                $"+{Percent(TerminusTuning.AbyssalRitualOverchargeMinMoveSpeedBonus)} move speed and " +
                $"+{Percent(TerminusTuning.AbyssalRitualOverchargeMinDamageBonus)} damage, scaling linearly to " +
                $"+{Percent(TerminusTuning.AbyssalRitualOverchargeMaxMoveSpeedBonus)} move speed and " +
                $"+{Percent(TerminusTuning.AbyssalRitualOverchargeMaxDamageBonus)} damage at 100%. " +
                "The Dismissal explosion does not get the damage bonus.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_BURST",
                "<style=cKeywordName>Abyssal Burst</style><style=cSub>Secondary hits explode for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalSecondaryBurstDamageCoefficient)} damage</style> " +
                $"in a {Number(TerminusTuning.AbyssalSecondaryBurstRadius)}m area.</style>");

            // Skill-transform display while Abyssal Empowering is active.
            // Each variant only states what it adds or changes.
            Modules.Language.Add(TokenPrefix + "PRIMARY_EMPOWERED_NAME", "Abyssal Massacre Axe");
            Modules.Language.Add(TokenPrefix + "PRIMARY_EMPOWERED_DESCRIPTION",
                $"Each swing also fires a <style=cIsDamage>{Percent(TerminusTuning.AbyssalAxeBeamDamageCoefficient)} damage</style> " +
                "abyssal beam that <style=cIsUtility>grounds</style> enemies it hits. " +
                $"Beam hits also restore <style=cIsUtility>{Percent(TerminusTuning.AbyssalEnergyHitRefundFraction * TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier)} max Abyssal Energy</style> " +
                $"and <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit * TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier)} Calamity Charge</style>.");
            Modules.Language.Add(TokenPrefix + "CLEAVE_EMPOWERED_NAME", "Abyssal Seismic Cleave");
            Modules.Language.Add(TokenPrefix + "CLEAVE_EMPOWERED_DESCRIPTION",
                $"Each swing also fires a <style=cIsDamage>{Percent(TerminusTuning.AbyssalSeismicCleaveBeamDamageCoefficient)} damage</style> " +
                "abyssal beam that <style=cIsUtility>grounds</style> enemies it hits. The slam echoes after a short delay for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalSecondSlamDamageFraction)}</style> damage. " +
                $"Beam and echo hits also restore <style=cIsUtility>{Percent(TerminusTuning.AbyssalEnergyHitRefundFraction * TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier)} max Abyssal Energy</style> " +
                $"and <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit * TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier)} Calamity Charge</style>.");
            Modules.Language.Add(TokenPrefix + "SECONDARY_EMPOWERED_NAME", "Abyssal Calamity Bullet");
            Modules.Language.Add(TokenPrefix + "SECONDARY_EMPOWERED_DESCRIPTION",
                "Each hit also bursts in an <style=cIsDamage>Abyssal Burst</style> for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalSecondaryBurstDamageCoefficient)} damage</style> " +
                $"in a {Number(TerminusTuning.AbyssalSecondaryBurstRadius)}m area. " +
                $"Burst hits also restore <style=cIsUtility>{Percent(TerminusTuning.AbyssalEnergyHitRefundFraction * TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier)} max Abyssal Energy</style> " +
                $"and <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit * TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier)} Calamity Charge</style>.");
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_RUPTURE",
                "<style=cKeywordName>Abyssal Rupture</style><style=cSub>Empowered Calamity Blast explosions collapse again for " +
                $"{Percent(TerminusTuning.AbyssalSupernovaRuptureDamageFraction)} of the blast damage in a " +
                $"{Number(TerminusTuning.AbyssalSupernovaRuptureRadiusMultiplier)}x radius, pulling enemies in and slowing them for " +
                $"{Number(TerminusTuning.AbyssalSupernovaRuptureSlowDuration)}s.</style>");
            Modules.Language.Add(TokenPrefix + "SUPERNOVA_EMPOWERED_NAME", "Abyssal Calamity Blast");
            Modules.Language.Add(TokenPrefix + "SUPERNOVA_EMPOWERED_DESCRIPTION",
                "Explosion also collapses into an <style=cIsDamage>Abyssal Rupture</style> for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalSupernovaRuptureDamageFraction)} of the blast damage</style> " +
                $"in a {Number(TerminusTuning.AbyssalSupernovaRuptureRadiusMultiplier)}x radius, pulling enemies in and slowing them for " +
                $"{Number(TerminusTuning.AbyssalSupernovaRuptureSlowDuration)}s. " +
                $"Rupture hits also restore <style=cIsUtility>{Percent(TerminusTuning.AbyssalEnergyHitRefundFraction * TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier)} max Abyssal Energy</style> " +
                $"and <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit * TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier)} Calamity Charge</style>.");
            Modules.Language.Add(TokenPrefix + "UTILITY_EMPOWERED_NAME", "Abyssal Shatterfall");
            Modules.Language.Add(TokenPrefix + "UTILITY_EMPOWERED_DESCRIPTION",
                "The slam also sends an abyssal aftershock for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalFaultLineRepeatDamageFraction)}</style> damage " +
                $"in a {Number(TerminusTuning.AbyssalAftershockRadiusMultiplier)}x radius after a short delay. " +
                "<style=cIsUtility>Crush</style> slam also echoes for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalFaultLineRepeatDamageFraction)}</style> damage. " +
                $"Aftershock hits also restore <style=cIsUtility>{Percent(TerminusTuning.AbyssalEnergyHitRefundFraction * TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier)} max Abyssal Energy</style> " +
                $"and <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit * TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier)} Calamity Charge</style>.");
            Modules.Language.Add(TokenPrefix + "RIFT_EMPOWERED_NAME", "Abyssal Rift Step");
            Modules.Language.Add(TokenPrefix + "RIFT_EMPOWERED_DESCRIPTION",
                "Leaves an abyssal rupture at the departure point for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalRiftDamageCoefficient * TerminusTuning.AbyssalRiftEmpoweredEchoFraction)} damage</style> " +
                $"in a {Number(TerminusTuning.AbyssalRiftRadius)}m area. It <style=cIsHealth>slows</style> enemies and pulls them toward its center. " +
                $"Rupture hits also restore <style=cIsUtility>{Percent(TerminusTuning.AbyssalEnergyHitRefundFraction * TerminusTuning.AbyssalEmpoweredExtraRefundMultiplier)} max Abyssal Energy</style> " +
                $"and <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit * TerminusTuning.AbyssalEmpoweredExtraChargeMultiplier)} Calamity Charge</style>.");
            Modules.Language.Add(TokenPrefix + "RITUAL_EMPOWERED_NAME", "Abyssal Dismissal");
            Modules.Language.Add(TokenPrefix + "RITUAL_EMPOWERED_DESCRIPTION",
                "Ends <style=cIsUtility>Abyssal Empowering</style> instead of starting it. " +
                "At the end, an abyssal explosion deals " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AbyssalDismissalExplosionDamageCoefficient)} damage</style> " +
                $"in a {Number(TerminusTuning.AbyssalDismissalExplosionRadius)}m area, growing with time spent empowered.");

            Modules.Language.Add(TokenPrefix + "SPECIAL_NAME", "Power Siphon");
            Modules.Language.Add(TokenPrefix + "SPECIAL_DESCRIPTION",
                "Hold to raise a funnel that blocks frontal ranged attacks and builds Calamity Charges. " +
                $"Drains <style=cIsUtility>Abyssal Energy</style> at {Number(TerminusTuning.SiphonDrainPerSecond)}/s while held; needs " +
                $"{Number(TerminusTuning.SiphonMinToRaisePoints)} to raise.");

            Modules.Language.Add(TokenPrefix + "TALENT", "Talent");
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_ARMOR",
                "<style=cKeywordName>Abyssal Armor</style><style=cSub>Each held Calamity Charge grants " +
                $"<style=cIsHealing>{Number(TerminusTuning.UndyingArmorPerCharge)} armor</style> and strengthens " +
                "<style=cIsUtility>Abyssal Energy</style> skills. " +
                $"Charges past {TerminusTuning.MaxCharges} give less armor.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_UNDYING_VITALITY",
                "<style=cKeywordName>Undying Vitality</style><style=cSub>Each stack adds " +
                $"<style=cIsHealing>+{Percent(TerminusTuning.UndyingHealthFractionPerKillStack)} base health</style> " +
                "(flat base health, so health multipliers scale it), up to " +
                $"{TerminusTuning.UndyingHealthStackCap} stacks " +
                $"(~+{Percent(TerminusTuning.UndyingHealthFractionPerKillStack * TerminusTuning.UndyingHealthStackCap)} base health). " +
                $"Kills grant stacks; {Percent(TerminusTuning.UndyingStageStackKeepFraction)} of a stage's stacks become permanent at the next stage.</style>");
            Modules.Language.Add(TokenPrefix + "TALENT_UNDYING_NAME", "Undying");
            Modules.Language.Add(TokenPrefix + "TALENT_UNDYING_DESCRIPTION",
                "Held <style=cIsUtility>Calamity Charges</style> grant <style=cIsUtility>Abyssal Armor</style> and empower " +
                "<style=cIsUtility>Abyssal Energy</style> skills. Kills grant <style=cIsUtility>Undying Vitality</style> " +
                $"stacks; {Percent(TerminusTuning.UndyingStageStackKeepFraction)} of a stage's stacks become permanent after changing stages.");
            Modules.Language.Add(TokenPrefix + "TALENT_CRUSH_NAME", "Crush");
            Modules.Language.Add(TokenPrefix + "TALENT_CRUSH_DESCRIPTION",
                $"Shatterfall slam becomes a <style=cIsDamage>Stunning</style> " +
                $"<style=cIsDamage>{Number(TerminusTuning.CrushRadius)}m</style> blast that pulls enemies in and sends two " +
                "damaging aftershocks that also slow. Enemies immune to stun are <style=cIsDamage>Weakened</style> instead. " +
                $"Rift Step range increases to {Number(TerminusTuning.AbyssalRiftRange * TerminusTuning.AbyssalRiftCrushRangeMultiplier)}m, " +
                $"and its arrival becomes a <style=cIsDamage>{Number(TerminusTuning.CrushRadius)}m Crush slam</style> " +
                $"for <style=cIsDamage>{Percent(TerminusTuning.AbyssalRiftCrushDamageCoefficient)} damage</style> that pulls, " +
                "stuns, launches, and sends two slowing shockwaves. Its abyssal departure rupture is unchanged.");
            Modules.Language.Add(TokenPrefix + "TALENT_DECIMATION_NAME", "Decimation");
            Modules.Language.Add(TokenPrefix + "TALENT_DECIMATION_DESCRIPTION",
                $"Calamity Bullet and Calamity Blast fire {TerminusTuning.DecimationTracersPerShot} per cast instead of one. " +
                "Calamity Bullet becomes a homing AOE. Gain " +
                $"<style=cIsUtility>{Percent(TerminusTuning.DecimationChargeGainMultiplier - 1f)} more Calamity Charge</style> at low charges.");
            Modules.Language.Add(TokenPrefix + "KEYWORD_SEETHING",
                "<style=cKeywordName>Seething</style><style=cSub>Each Apoptosis percent grants armor, damage, " +
                "and size, but reduces move and attack speed.</style>");
            Modules.Language.Add(TokenPrefix + "TALENT_SEETHINGRAGE_NAME", "Seething Rage");
            Modules.Language.Add(TokenPrefix + "TALENT_SEETHINGRAGE_DESCRIPTION",
                "<style=cIsUtility>Seething</style>. You grow larger and stronger as " +
                "<style=cIsUtility>Apoptosis</style> rises. At max, <style=cIsHealth>Rage</style> sacrifices health " +
                "for extra damage on actions.");
        }

        static string Percent(float value)
        {
            return Number(value * 100f) + "%";
        }

        static string Number(float value)
        {
            // Two decimals so small tuning values such as +0.01 scale read correctly.
            return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        void RegisterStates()
        {
            Modules.Content.AddEntityState(typeof(TerminusMainState));
            Modules.Content.AddEntityState(typeof(TerminusSpawnState));
            Modules.Content.AddEntityState(typeof(MassacreAxe));
            Modules.Content.AddEntityState(typeof(SeismicCleave));
            Modules.Content.AddEntityState(typeof(CalamityBlast));
            Modules.Content.AddEntityState(typeof(CalamitySupernova));
            Modules.Content.AddEntityState(typeof(Shatterfall));
            Modules.Content.AddEntityState(typeof(PowerSiphon));
            Modules.Content.AddEntityState(typeof(RiftStep));
            Modules.Content.AddEntityState(typeof(UndyingOath));
            Modules.Content.AddEntityState(typeof(AbyssalRitual));
            Modules.Content.AddEntityState(typeof(TalentState));
            Modules.Content.AddEntityState(typeof(TerminusDeathState));
        }

        void CreatePlaceholderBody()
        {
            GameObject commandoBody = LegacyResourcesAPI.Load<GameObject>(
                "Prefabs/CharacterBodies/CommandoBody");
            if (!commandoBody)
                throw new System.InvalidOperationException("Could not load the Commando body.");

            bodyPrefab = PrefabAPI.InstantiateClone(commandoBody, BodyName);
            prefabCharacterBody = bodyPrefab.GetComponent<CharacterBody>();
            prefabCharacterBody.baseNameToken = TokenPrefix + "NAME";
            prefabCharacterBody.subtitleNameToken = TokenPrefix + "SUBTITLE";
            prefabCharacterBody.bodyColor = new Color(0.55f, 0.75f, 0.45f);
            prefabCharacterBody.portraitIcon = Modules.TerminusIcons.Portrait ?
                Modules.TerminusIcons.Portrait.texture : prefabCharacterBody.portraitIcon;

            prefabCharacterBody.autoCalculateLevelStats = false;
            prefabCharacterBody.baseMaxHealth = TerminusTuning.BaseHealth;
            prefabCharacterBody.levelMaxHealth = TerminusTuning.HealthPerLevel;
            prefabCharacterBody.baseRegen = TerminusTuning.BaseRegen;
            prefabCharacterBody.levelRegen = TerminusTuning.RegenPerLevel;
            prefabCharacterBody.baseArmor = TerminusTuning.BaseArmor;
            prefabCharacterBody.levelArmor = 0f;
            prefabCharacterBody.baseDamage = TerminusTuning.BaseDamage;
            prefabCharacterBody.levelDamage = TerminusTuning.DamagePerLevel;
            prefabCharacterBody.baseMoveSpeed = TerminusTuning.BaseMoveSpeed;
            prefabCharacterBody.levelMoveSpeed = 0f;
            prefabCharacterBody.baseJumpPower = TerminusTuning.BaseJumpPower;
            prefabCharacterBody.levelJumpPower = TerminusTuning.JumpPowerPerLevel;
            prefabCharacterBody.baseJumpCount = 1;
            prefabCharacterBody.sprintingSpeedMultiplier = 1.45f;
            prefabCharacterBody.preferredPodPrefab = null;
            prefabCharacterBody.preferredInitialStateType =
                new EntityStates.SerializableEntityStateType(typeof(TerminusSpawnState));
            GameObject dotCrosshair = LegacyResourcesAPI.Load<GameObject>("Prefabs/Crosshair/SimpleDotCrosshair");
            if (dotCrosshair)
                prefabCharacterBody.defaultCrosshairPrefab = dotCrosshair;

            if (!bodyPrefab.GetComponent<TerminusCalamityCharge>())
                bodyPrefab.AddComponent<TerminusCalamityCharge>();
            if (!bodyPrefab.GetComponent<TerminusAbyssalEnergyMeter>())
                bodyPrefab.AddComponent<TerminusAbyssalEnergyMeter>();
            if (!bodyPrefab.GetComponent<TerminusApoptosis>())
                bodyPrefab.AddComponent<TerminusApoptosis>();
            if (!bodyPrefab.GetComponent<TerminusTalent>())
                bodyPrefab.AddComponent<TerminusTalent>();
            if (!bodyPrefab.GetComponent<TerminusSiphonAnchor>())
                bodyPrefab.AddComponent<TerminusSiphonAnchor>();
            if (!bodyPrefab.GetComponent<TerminusActionLock>())
                bodyPrefab.AddComponent<TerminusActionLock>();
            if (!bodyPrefab.GetComponent<TerminusSeethingRage>())
                bodyPrefab.AddComponent<TerminusSeethingRage>();
            if (!bodyPrefab.GetComponent<TerminusUndying>())
                bodyPrefab.AddComponent<TerminusUndying>();
            if (!bodyPrefab.GetComponent<TerminusSizeController>())
                bodyPrefab.AddComponent<TerminusSizeController>();
            if (!bodyPrefab.GetComponent<TerminusAbyssalEmpowering>())
                bodyPrefab.AddComponent<TerminusAbyssalEmpowering>();
            if (!bodyPrefab.GetComponent<TerminusOathChargeBar>())
                bodyPrefab.AddComponent<TerminusOathChargeBar>();
            if (!bodyPrefab.GetComponent<TerminusCameraFacing>())
                bodyPrefab.AddComponent<TerminusCameraFacing>();

            Modules.Content.AddCharacterBodyPrefab(bodyPrefab);
            Log.Message("Created the Terminus placeholder body from Commando.");
        }

        /// <summary>
        /// Swaps the Commando geometry for the bundled Terminus model.
        /// Falls back to the placeholder when the bundle is missing.
        /// </summary>
        void AttachBundledModel()
        {
            assetBundle = Modules.Asset.LoadAssetBundle("terminusassetbundle");
            GameObject bundledModel = assetBundle ? assetBundle.LoadAsset<GameObject>("mdlTerminus") : null;
            if (!bundledModel)
            {
                Log.Message("Terminus model bundle not found. Using the Commando placeholder.");
                return;
            }

            ModelLocator modelLocator = bodyPrefab.GetComponent<ModelLocator>();
            Transform modelBase = modelLocator.modelBaseTransform;
            Transform commandoModel = modelLocator.modelTransform;

            // Parent under the CharacterModel root, not ModelBase: SkinDef baking
            // resolves renderer paths relative to the CharacterModel.
            // The model prefab already carries its final scale (2.99x the
            // normalized Paladins model). ModelBase is moved to the body root
            // so the model is centered on the physical capsule and scales around
            // its center during Seething Rage.
            modelBase.localPosition = Vector3.zero;
            modelBase.localRotation = Quaternion.identity;
            GameObject instance = UnityEngine.Object.Instantiate(bundledModel, commandoModel, false);
            instance.name = "mdlTerminus";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = bundledModel.transform.localScale;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer.sharedMaterial)
                    renderer.sharedMaterial = renderer.sharedMaterial.SetHopooMaterial().ApplyCharacterLook();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // Hide the Commando geometry but keep its hurtbox and animator.
            // Our Terminus renderers are children of the Commando model now,
            // so they must be excluded from this loop.
            System.Collections.Generic.HashSet<Renderer> terminusRenderers =
                new System.Collections.Generic.HashSet<Renderer>(renderers);
            Renderer[] commandoRenderers = commandoModel.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < commandoRenderers.Length; i++)
            {
                if (terminusRenderers.Contains(commandoRenderers[i]))
                    continue;
                commandoRenderers[i].enabled = false;
            }
            for (int i = 0; i < renderers.Length; i++)
                renderers[i].enabled = true;

            // Footsteps are played by TerminusMainState, synced to the run cycle.
            FootstepHandler commandoFootsteps = commandoModel.GetComponentInChildren<FootstepHandler>(true);
            if (commandoFootsteps)
                commandoFootsteps.enabled = false;

            // The hidden Commando animator still fired its animation events
            // (jump/land sounds, footsteps). Its bones stay for the hurtbox.
            Animator commandoAnimator = commandoModel.GetComponent<Animator>();
            if (commandoAnimator)
                commandoAnimator.enabled = false;
            AimAnimator[] commandoAimAnimators = commandoModel.GetComponentsInChildren<AimAnimator>(true);
            for (int i = 0; i < commandoAimAnimators.Length; i++)
                commandoAimAnimators[i].enabled = false;

            // ChildLocator only accepts its own children, so register the
            // Terminus renderers on a locator that lives on the Terminus model.
            ChildLocator locator = instance.GetComponent<ChildLocator>();
            if (!locator)
                locator = instance.AddComponent<ChildLocator>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!locator.FindChild(renderers[i].gameObject.name))
                    locator.AddChild(renderers[i].gameObject.name, renderers[i].transform);
            }

            // Paladin-style swing bones: the melee effect rides these, and they
            // alternate per combo step.
            Transform leftHand = TerminusModelAnimator.FindBone(commandoModel, "l_hand");
            Transform rightHand = TerminusModelAnimator.FindBone(commandoModel, "r_hand");
            if (leftHand && !locator.FindChild("SwingLeft"))
            {
                Transform swingLeft = new GameObject("SwingLeft").transform;
                swingLeft.SetParent(leftHand, false);
                locator.AddChild("SwingLeft", swingLeft);
            }
            if (rightHand && !locator.FindChild("SwingRight"))
            {
                Transform swingRight = new GameObject("SwingRight").transform;
                swingRight.SetParent(rightHand, false);
                locator.AddChild("SwingRight", swingRight);
            }

            // Dedicated blast muzzle on the left finger bone. Use a unique name:
            // the Commando locator already has SwingLeft/SwingRight entries, and
            // AddChild silently skips a name that already exists.
            Transform blastMuzzle = TerminusModelAnimator.FindBone(commandoModel, "l_finger1");
            if (blastMuzzle && !locator.FindChild("TerminusBlastMuzzle"))
                locator.AddChild("TerminusBlastMuzzle", blastMuzzle);

            // BulletAttack resolves muzzle names on modelLocator.modelTransform's
            // ChildLocator (the Commando model root), so register it there too.
            ChildLocator commandoLocator = commandoModel.GetComponent<ChildLocator>();
            if (commandoLocator)
            {
                RegisterChild(commandoLocator, locator, "TerminusBlastMuzzle");
                RegisterChild(commandoLocator, locator, "SwingLeft");
                RegisterChild(commandoLocator, locator, "SwingRight");
            }

            CharacterModel characterModel = commandoModel.GetComponent<CharacterModel>();
            SkinnedMeshRenderer[] skinnedRenderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            CharacterModel.RendererInfo[] rendererInfos = new CharacterModel.RendererInfo[skinnedRenderers.Length];
            for (int i = 0; i < skinnedRenderers.Length; i++)
            {
                rendererInfos[i] = new CharacterModel.RendererInfo
                {
                    renderer = skinnedRenderers[i],
                    defaultMaterial = skinnedRenderers[i].sharedMaterial,
                    ignoreOverlays = false
                };
            }
            characterModel.baseRendererInfos = rendererInfos;

            SetupBodySkins(commandoModel, characterModel, skinnedRenderers);
            SetupItemDisplays(characterModel);
            GroundModel(instance, modelBase, skinnedRenderers);
            FitHurtboxToModel(skinnedRenderers);
            FitPhysicalCapsuleToModel(skinnedRenderers);
            DumpModelDebug(instance, modelBase, skinnedRenderers);
            SetupCamera();

            TerminusModelAnimator modelAnimator = bodyPrefab.GetComponent<TerminusModelAnimator>();
            if (!modelAnimator)
                modelAnimator = bodyPrefab.AddComponent<TerminusModelAnimator>();
            modelAnimator.animator = instance.GetComponentInChildren<Animator>(true);
            Log.Message($"Attached the bundled Terminus model with {skinnedRenderers.Length} renderers.");
        }

        void SetupBodySkins(Transform commandoModel, CharacterModel characterModel,
            SkinnedMeshRenderer[] skinnedRenderers)
        {
            ModelSkinController skinController = commandoModel.GetComponent<ModelSkinController>();
            if (!skinController)
                skinController = commandoModel.gameObject.AddComponent<ModelSkinController>();

            Sprite defaultIcon = Modules.Skins.CreatePaletteIcon(
                new Color(0.42f, 0.24f, 0.58f), new Color(0.50f, 0.50f, 0.50f),
                new Color(0.25f, 0.50f, 0.20f), new Color(0.12f, 0.12f, 0.12f));
            SkinDef defaultSkin = Modules.Skins.CreateSkinDef("TerminusDefault", defaultIcon,
                characterModel.baseRendererInfos, characterModel.gameObject);
            defaultSkin.nameToken = TokenPrefix + "SKIN_DEFAULT";
            defaultSkin.skinDefParams.meshReplacements = CurrentMeshReplacements(skinnedRenderers);

            System.Collections.Generic.List<SkinDef> skins =
                new System.Collections.Generic.List<SkinDef> { defaultSkin };
            SkinDef abominable = BuildAbominableSkin(characterModel);
            if (abominable)
                skins.Add(abominable);
            skinController.skins = skins.ToArray();
        }

        static SkinDefParams.MeshReplacement[] CurrentMeshReplacements(SkinnedMeshRenderer[] renderers)
        {
            SkinDefParams.MeshReplacement[] replacements =
                new SkinDefParams.MeshReplacement[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                replacements[i] = new SkinDefParams.MeshReplacement
                {
                    renderer = renderers[i],
                    mesh = renderers[i].sharedMesh
                };
            }
            return replacements;
        }

        SkinDef BuildAbominableSkin(CharacterModel characterModel)
        {
            GameObject abomPrefab = assetBundle ? assetBundle.LoadAsset<GameObject>("mdlTerminusAbominable") : null;
            if (!abomPrefab)
            {
                Log.Warning("Abominable skin prefab is missing from the bundle.");
                return null;
            }

            SkinnedMeshRenderer abomBody = FindRenderer(abomPrefab.transform, "TerminusBody");
            SkinnedMeshRenderer abomHead = FindRenderer(abomPrefab.transform, "TerminusHead");
            SkinnedMeshRenderer abomAxe = FindRenderer(abomPrefab.transform, "TerminusAxe");
            if (!abomBody || !abomHead || !abomBody.sharedMesh || !abomHead.sharedMesh)
            {
                Log.Error("Abominable skin setup failed: body or head renderer is missing.");
                return null;
            }

            Sprite icon = Modules.Skins.CreatePaletteIcon(
                new Color(0.95f, 0.95f, 0.95f), new Color(0.95f, 0.90f, 0.80f),
                new Color(0.60f, 0.80f, 1f), new Color(0.15f, 0.15f, 0.15f));
            SkinDef skin = Modules.Skins.CreateSkinDef("TerminusAbominable", icon,
                characterModel.baseRendererInfos, characterModel.gameObject,
                Modules.TerminusUnlockables.AbominableUnlockable);
            skin.nameToken = TokenPrefix + "SKIN_ABOMINABLE";

            CharacterModel.RendererInfo[] infos =
                (CharacterModel.RendererInfo[])skin.skinDefParams.rendererInfos.Clone();
            System.Collections.Generic.List<SkinDefParams.MeshReplacement> replacements =
                new System.Collections.Generic.List<SkinDefParams.MeshReplacement>();
            System.Collections.Generic.List<SkinDefParams.GameObjectActivation> activations =
                new System.Collections.Generic.List<SkinDefParams.GameObjectActivation>();

            for (int i = 0; i < infos.Length; i++)
            {
                Renderer renderer = infos[i].renderer;
                string materialName = renderer.sharedMaterial ?
                    renderer.sharedMaterial.name.ToLowerInvariant() : string.Empty;
                string objectName = renderer.gameObject.name.ToLowerInvariant();

                SkinnedMeshRenderer target;
                if (materialName.Contains("_wep_") || materialName.Contains("weapon") || objectName.Contains("axe"))
                    target = abomAxe;
                else if (materialName.Contains("_acc_") || materialName.Contains("head") || objectName.Contains("head"))
                    target = abomHead;
                else if (materialName.Contains("crystal"))
                {
                    // The Abominable model has no crystal renderer.
                    activations.Add(new SkinDefParams.GameObjectActivation
                    {
                        gameObject = renderer.gameObject,
                        shouldActivate = false
                    });
                    continue;
                }
                else
                    target = abomBody;

                if (!target || !target.sharedMesh)
                    continue;

                Material material = target.sharedMaterial ?
                    target.sharedMaterial.SetHopooMaterial().ApplyCharacterLook() : infos[i].defaultMaterial;
                infos[i].defaultMaterial = material;
                replacements.Add(new SkinDefParams.MeshReplacement
                {
                    renderer = (SkinnedMeshRenderer)renderer,
                    mesh = target.sharedMesh
                });
            }

            skin.skinDefParams.rendererInfos = infos;
            skin.skinDefParams.meshReplacements = replacements.ToArray();
            skin.skinDefParams.gameObjectActivations = activations.ToArray();
            Log.Message($"Abominable skin: {replacements.Count} mesh replacements, " +
                $"{activations.Count} deactivations.");
            return skin;
        }

        static readonly System.Collections.Generic.Dictionary<string, string> BoneMap =
            new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "chest", "spine2" }, { "upperchest", "spine2" }, { "spine", "spine1" },
            { "pelvis", "pelvis" }, { "hips", "pelvis" },
            { "neck", "neck" }, { "head", "head" },
            { "shoulder.l", "l_clavicle" }, { "shoulder.r", "r_clavicle" },
            { "upperarm.l", "l_upperarm" }, { "upperarm.r", "r_upperarm" },
            { "lowerarm.l", "l_forearm" }, { "lowerarm.r", "r_forearm" },
            { "hand.l", "l_hand" }, { "hand.r", "r_hand" },
            { "thigh.l", "l_thigh" }, { "thigh.r", "r_thigh" },
            { "calf.l", "l_calf" }, { "calf.r", "r_calf" },
            { "foot.l", "l_foot" }, { "foot.r", "r_foot" },
            { "toe.l", "l_toe0" }, { "toe.r", "r_toe0" }
        };

        void SetupItemDisplays(CharacterModel characterModel)
        {
            if (!characterModel)
                return;
            ItemDisplayRuleSet ruleSet = ScriptableObject.CreateInstance<ItemDisplayRuleSet>();
            ruleSet.name = "idrsTerminus";
            characterModel.itemDisplayRuleSet = ruleSet;

            GameObject commandoBody = RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/CharacterBodies/CommandoBody");
            CharacterModel commandoModel = commandoBody
                ? commandoBody.GetComponent<ModelLocator>().modelTransform.GetComponent<CharacterModel>()
                : null;
            ItemDisplayRuleSet sourceSet = commandoModel ? commandoModel.itemDisplayRuleSet : null;
            if (!sourceSet)
            {
                Log.Warning("Terminus: no source display rules to copy from.");
                return;
            }

            // Copy every Commando rule, remapping its bone to the Terminus rig.
            System.Collections.Generic.List<ItemDisplayRuleSet.KeyAssetRuleGroup> groups =
                new System.Collections.Generic.List<ItemDisplayRuleSet.KeyAssetRuleGroup>();
            ItemDisplayRuleSet.KeyAssetRuleGroup[] sourceGroups = sourceSet.keyAssetRuleGroups;
            int rulesCopied = 0;
            for (int i = 0; i < sourceGroups.Length; i++)
            {
                if (!sourceGroups[i].keyAsset)
                    continue;
                ItemDisplayRule[] sourceRules = sourceGroups[i].displayRuleGroup.rules;
                System.Collections.Generic.List<ItemDisplayRule> rules =
                    new System.Collections.Generic.List<ItemDisplayRule>(sourceRules.Length);
                for (int j = 0; j < sourceRules.Length; j++)
                {
                    ItemDisplayRule rule = sourceRules[j];
                    if (rule.ruleType != ItemDisplayRuleType.ParentedPrefab || !rule.followerPrefab)
                        continue;
                    string bone;
                    if (!BoneMap.TryGetValue(rule.childName, out bone))
                        bone = "spine2";
                    rule.childName = bone;
                    rules.Add(rule);
                    rulesCopied++;
                }
                if (rules.Count == 0)
                    continue;
                groups.Add(new ItemDisplayRuleSet.KeyAssetRuleGroup
                {
                    keyAsset = sourceGroups[i].keyAsset,
                    displayRuleGroup = new DisplayRuleGroup { rules = rules.ToArray() }
                });
            }
            ruleSet.keyAssetRuleGroups = groups.ToArray();
            Log.Message($"Terminus item display rules: {groups.Count} items, {rulesCopied} rules.");
        }

        static void RegisterChild(ChildLocator target, ChildLocator source, string childName)
        {
            if (target.FindChild(childName))
                return;
            Transform child = source.FindChild(childName);
            if (!child)
                return;
            try
            {
                target.AddChild(childName, child);
                Log.Debug("Model", $"Registered {childName} on the character ChildLocator.");
            }
            catch (System.Exception exception)
            {
                Log.Warning($"Could not register {childName}: {exception.Message}");
            }
        }

        static SkinnedMeshRenderer FindRenderer(Transform root, string name)
        {
            SkinnedMeshRenderer[] renderers = root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].gameObject.name == name)
                    return renderers[i];
            }
            return null;
        }

        void DumpModelDebug(GameObject instance, Transform modelBase, SkinnedMeshRenderer[] renderers)
        {
            if (!Modules.TerminusConfig.IsDebugTagEnabled("Model"))
                return;

            Log.Debug("Model", $"ModelScale={ModelScale} localScale={instance.transform.localScale} " +
                $"lossyScale={instance.transform.lossyScale} localPos={instance.transform.localPosition}");
            Log.Debug("Model", $"modelBase pos={modelBase.position} scale={modelBase.lossyScale} " +
                $"bodyRoot pos={bodyPrefab.transform.position} scale={bodyPrefab.transform.lossyScale}");

            Physics.SyncTransforms();
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                Log.Debug("Model", $"renderer {renderer.gameObject.name} enabled={renderer.enabled} " +
                    $"mat={(renderer.sharedMaterial ? renderer.sharedMaterial.name : "null")} " +
                    $"boundsC={renderer.bounds.center} boundsS={renderer.bounds.size} " +
                    $"localBoundsC={renderer.localBounds.center} localBoundsS={renderer.localBounds.size} " +
                    $"offScreen={renderer.updateWhenOffscreen}");
            }

            CapsuleCollider bodyCapsule = bodyPrefab.GetComponent<CapsuleCollider>();
            if (bodyCapsule)
                Log.Debug("Model", $"body capsule height={bodyCapsule.height:0.##} radius={bodyCapsule.radius:0.##} " +
                    $"center={bodyCapsule.center} direction={bodyCapsule.direction}");
            Transform cameraPivot = bodyPrefab.transform.Find("CameraPivot");
            if (cameraPivot)
                Log.Debug("Model", $"camera pivot local={cameraPivot.localPosition} world={cameraPivot.position}");
            Log.Debug("Model", $"coreTransform={prefabCharacterBody.overrideCoreTransform} " +
                $"mainHurtbox={prefabCharacterBody.mainHurtBox}");
        }

        void SetupCamera()
        {
            CameraTargetParams cameraTarget = bodyPrefab.GetComponent<CameraTargetParams>();
            if (!cameraTarget || !cameraTarget.cameraParams)
                return;

            // Vanilla offsets, nudged 5%: a per-body copy lets Seething Rage scale
            // the distance with his size without touching the shared asset.
            CharacterCameraParams parameters = UnityEngine.Object.Instantiate(cameraTarget.cameraParams);
            Vector3 baseCameraPos = parameters.data.idealLocalCameraPos.value;
            parameters.data.idealLocalCameraPos.value =
                new Vector3(baseCameraPos.x, baseCameraPos.y * 1.05f, baseCameraPos.z * 1.05f) *
                TerminusSeethingRage.BaseSizeMultiplier;
            // CommandoBody's CameraTargetParams.cameraPivotTransform is empty, so
            // the game uses pivotVerticalOffset from the body root. Lift THAT,
            // not the unused CameraPivot child transform.
            parameters.data.pivotVerticalOffset.value =
                parameters.data.pivotVerticalOffset.value * 1.05f + TerminusTuning.CameraPivotLift;
            cameraTarget.cameraParams = parameters;

            Transform pivot = bodyPrefab.transform.Find("CameraPivot");
            if (pivot)
                pivot.localPosition *= 1.05f;
            Log.Message($"Terminus camera offset by 5% and pivot lifted by {TerminusTuning.CameraPivotLift:0.##}.");
        }

        // Same handling as Drogoz: fit the main hurtbox to the model bounds and
        // make it the body's core transform.
        void FitHurtboxToModel(SkinnedMeshRenderer[] renderers)
        {
            if (!prefabCharacterBody)
                return;
            HurtBox mainHurtbox = prefabCharacterBody.mainHurtBox;
            if (!mainHurtbox && prefabCharacterBody.modelLocator &&
                prefabCharacterBody.modelLocator.modelTransform)
            {
                HurtBoxGroup group = prefabCharacterBody.modelLocator.modelTransform
                    .GetComponent<HurtBoxGroup>();
                if (!group)
                    group = prefabCharacterBody.modelLocator.modelTransform
                        .GetComponentInChildren<HurtBoxGroup>(true);
                if (group)
                    mainHurtbox = group.mainHurtBox;
            }
            if (!mainHurtbox)
            {
                Log.Warning("Terminus: no main hurtbox to fit.");
                return;
            }

            Physics.SyncTransforms();
            Bounds bounds = new Bounds();
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                string name = renderers[i].gameObject.name.ToLowerInvariant();
                string material = renderers[i].sharedMaterial ?
                    renderers[i].sharedMaterial.name.ToLowerInvariant() : string.Empty;
                if (name.Contains("axe") || name.Contains("wep") || material.Contains("_wep_"))
                    continue;
                if (!hasBounds)
                {
                    bounds = renderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }
            if (!hasBounds)
                return;

            Transform hurtboxTransform = mainHurtbox.transform;
            Transform parent = hurtboxTransform.parent;
            Vector3 bodyScale = parent ? parent.lossyScale : Vector3.one;
            float horizontalScale = Mathf.Max(0.0001f,
                Mathf.Max(Mathf.Abs(bodyScale.x), Mathf.Abs(bodyScale.z)));
            float verticalScale = Mathf.Max(0.0001f, Mathf.Abs(bodyScale.y));

            CapsuleCollider capsule = hurtboxTransform.GetComponent<CapsuleCollider>();
            if (!capsule)
                capsule = hurtboxTransform.gameObject.AddComponent<CapsuleCollider>();
            capsule.direction = 1;
            capsule.height = Mathf.Max(0.2f, bounds.size.y / verticalScale);
            capsule.radius = Mathf.Max(0.1f,
                Mathf.Min(bounds.size.x, bounds.size.z) * 0.3f / horizontalScale);
            capsule.center = Vector3.zero;
            capsule.isTrigger = true;

            hurtboxTransform.position = bounds.center;
            prefabCharacterBody.overrideCoreTransform = hurtboxTransform;
            Log.Message($"Terminus hurtbox fitted: height={capsule.height:0.##}, radius={capsule.radius:0.##}, " +
                $"model height={bounds.size.y:0.##}, body scale={prefabCharacterBody.gameObject.transform.lossyScale.y:0.##}.");
        }

        void FitPhysicalCapsuleToModel(SkinnedMeshRenderer[] renderers)
        {
            KinematicCharacterMotor motor = bodyPrefab.GetComponent<KinematicCharacterMotor>();
            if (!motor)
            {
                Log.Warning("Terminus: no KinematicCharacterMotor to fit.");
                return;
            }
            Physics.SyncTransforms();
            Bounds bounds = new Bounds();
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                string name = renderers[i].gameObject.name.ToLowerInvariant();
                string material = renderers[i].sharedMaterial ?
                    renderers[i].sharedMaterial.name.ToLowerInvariant() : string.Empty;
                if (name.Contains("axe") || name.Contains("wep") || material.Contains("_wep_"))
                    continue;
                if (!hasBounds)
                {
                    bounds = renderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }
            if (!hasBounds)
                return;
            Transform root = bodyPrefab.transform;
            Vector3 rootScale = root.lossyScale;
            float height = bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(rootScale.y));
            float width = Mathf.Min(bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(rootScale.x)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(rootScale.z)));
            // Physical capsule tracks the visible body. The root is the model
            // center, so the capsule offset stays zero and footPosition matches.
            float radius = Mathf.Max(0.1f, width * 0.4f);
            motor.SetCapsuleDimensions(radius, height, 0f);
            CapsuleCollider capsule = root.GetComponent<CapsuleCollider>();
            if (capsule)
            {
                capsule.direction = 1;
                capsule.isTrigger = false;
            }
            Log.Message($"Terminus physical capsule fitted: height={height:0.##}, radius={radius:0.##}, " +
                $"model height={bounds.size.y:0.##}.");
        }

        static void GroundModel(GameObject instance, Transform modelBase, SkinnedMeshRenderer[] renderers)
        {
            if (renderers.Length == 0)
                return;
            Physics.SyncTransforms();
            // Ground on everything except the axe: it hangs below the feet, and
            // the body mesh alone does not reach them.
            Bounds bounds = new Bounds();
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                string name = renderers[i].gameObject.name.ToLowerInvariant();
                string material = renderers[i].sharedMaterial ?
                    renderers[i].sharedMaterial.name.ToLowerInvariant() : string.Empty;
                if (name.Contains("axe") || name.Contains("wep") || material.Contains("_wep_"))
                    continue;
                if (!hasBounds)
                {
                    bounds = renderers[i].bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }
            }
            if (!hasBounds)
                return;

            // Center the model on the body root, matching the physical capsule.
            Vector3 target = modelBase.position + Vector3.up * TerminusTuning.ModelGroundOffset;
            instance.transform.position += target - bounds.center;
            Log.Debug("Model", $"Centered: boundsCenterY={bounds.center.y:0.##} baseY={modelBase.position.y:0.##} " +
                $"offset={TerminusTuning.ModelGroundOffset:0.##} localPos={instance.transform.localPosition}");
            Physics.SyncTransforms();
        }

        void InitializeEntityStateMachines()
        {
            Modules.Prefabs.ClearEntityStateMachines(bodyPrefab);
            Modules.Prefabs.AddMainEntityStateMachine(bodyPrefab, "Body",
                typeof(TerminusMainState), typeof(TerminusSpawnState));
            Modules.Prefabs.AddEntityStateMachine(bodyPrefab, "Weapon");
            // Each slot gets its own machine so the axe and the blast never
            // interrupt each other, and Siphon keeps running while attacking.
            Modules.Prefabs.AddEntityStateMachine(bodyPrefab, "Secondary");
            Modules.Prefabs.AddEntityStateMachine(bodyPrefab, "Utility");
            Modules.Prefabs.AddEntityStateMachine(bodyPrefab, "Special");

            CharacterDeathBehavior deathBehavior = bodyPrefab.GetComponent<CharacterDeathBehavior>();
            if (deathBehavior)
                deathBehavior.deathState = new EntityStates.SerializableEntityStateType(typeof(TerminusDeathState));
        }

        void InitializeSkills()
        {
            Modules.Skills.ClearGenericSkills(bodyPrefab);
            GenericSkill talent = Modules.Skills.CreateGenericSkillWithSkillFamily(bodyPrefab, "Talent", false);
            talent.loadoutTitleToken = TokenPrefix + "TALENT";
            Modules.Skills.CreateGenericSkillWithSkillFamily(bodyPrefab, SkillSlot.Primary);
            Modules.Skills.CreateGenericSkillWithSkillFamily(bodyPrefab, SkillSlot.Secondary);
            Modules.Skills.CreateGenericSkillWithSkillFamily(bodyPrefab, SkillSlot.Utility);
            Modules.Skills.CreateGenericSkillWithSkillFamily(bodyPrefab, SkillSlot.Special);

            Sprite primaryIcon = Modules.TerminusIcons.LoadEmbeddedSprite("WeaponAttack_Terminus_Icon.png")
                ?? LoadVanillaIcon("RoR2/Base/Commando/CommandoBodyFirePistol.asset");
            Sprite secondaryIcon = Modules.TerminusIcons.LoadEmbeddedSprite("Ability_Calamity_Blast.png")
                ?? LoadVanillaIcon("RoR2/Base/Commando/CommandoBodyFireShotgunBlast.asset");
            Sprite utilityIcon = Modules.TerminusIcons.LoadEmbeddedSprite("Ability_Shatterfall.png")
                ?? LoadVanillaIcon("RoR2/Base/Commando/CommandoBodyRoll.asset");
            Sprite specialIcon = Modules.TerminusIcons.LoadEmbeddedSprite("Ability_Power_Siphon.png")
                ?? LoadVanillaIcon("RoR2/Base/Commando/CommandoBodyBarrage.asset");
            Sprite passiveIcon = Modules.TerminusIcons.LoadEmbeddedSprite("Ability_Reanimate.png") ?? primaryIcon;

            MassacreAxeDef = CreatePrimarySkill("TerminusMassacreAxe",
                TokenPrefix + "PRIMARY_NAME", TokenPrefix + "PRIMARY_DESCRIPTION",
                typeof(MassacreAxe), primaryIcon, "KEYWORD_FLEETING", "KEYWORD_GROUNDING");

            SeismicCleaveDef = CreatePrimarySkill("TerminusSeismicCleave",
                TokenPrefix + "CLEAVE_NAME", TokenPrefix + "CLEAVE_DESCRIPTION",
                typeof(SeismicCleave), primaryIcon,
                "KEYWORD_FLEETING", "KEYWORD_GROUNDING", "KEYWORD_HEAVY");

            CalamityBlastDef = CreateSecondarySkill("TerminusCalamityBlast",
                TokenPrefix + "SECONDARY_NAME", TokenPrefix + "SECONDARY_DESCRIPTION",
                typeof(CalamityBlast), TerminusTuning.BlastCooldown, secondaryIcon,
                "KEYWORD_SIPHON");

            CalamitySupernovaDef = CreateSecondarySkill("TerminusCalamitySupernova",
                TokenPrefix + "SUPERNOVA_NAME", TokenPrefix + "SUPERNOVA_DESCRIPTION",
                typeof(CalamitySupernova), TerminusTuning.SupernovaCooldown, secondaryIcon,
                "KEYWORD_SIPHON");

            ShatterfallDef = CreateUtilitySkill("TerminusShatterfall",
                TokenPrefix + "UTILITY_NAME", TokenPrefix + "UTILITY_DESCRIPTION",
                typeof(Shatterfall), TerminusTuning.ShatterfallCooldown, utilityIcon,
                "KEYWORD_HEAVY", "KEYWORD_FLEETING", "KEYWORD_GROUNDING");

            RiftStepDef = CreateUtilitySkill("TerminusRiftStep",
                TokenPrefix + "RIFT_NAME", TokenPrefix + "RIFT_DESCRIPTION",
                typeof(RiftStep), TerminusTuning.AbyssalRiftCooldown, utilityIcon,
                "KEYWORD_GROUNDING");
            // Start Rift Step recharge after the teleport/reassembly finishes,
            // not while the player is still holding the placement.
            RiftStepDef.beginSkillCooldownOnSkillEnd = true;

            AbyssalRitualDef = CreateSpecialSkill("TerminusAbyssalRitual",
                TokenPrefix + "RITUAL_NAME", TokenPrefix + "RITUAL_DESCRIPTION",
                typeof(AbyssalRitual), TerminusTuning.AbyssalRitualCooldown, specialIcon, true,
                "KEYWORD_ABYSSAL_EMPOWERING", "KEYWORD_RITUAL_BOONS", "KEYWORD_SIPHON");
            // Cooldown is the minimum empowered time and the lockout after ending it.
            AbyssalRitualDef.baseRechargeInterval = TerminusTuning.AbyssalRitualCooldown;
            AbyssalRitualDef.requiredStock = 1;
            AbyssalRitualDef.stockToConsume = 1;
            AbyssalRitualDef.beginSkillCooldownOnSkillEnd = true;
            // Movement must not cancel the ritual channel.
            AbyssalRitualDef.canceledFromSprinting = false;

            PowerSiphonDef = CreateSpecialSkill("TerminusPowerSiphon",
                TokenPrefix + "SPECIAL_NAME", TokenPrefix + "SPECIAL_DESCRIPTION",
                typeof(PowerSiphon), 1f, specialIcon, true, "KEYWORD_SIPHON");

            RegisterSkillTransforms();

            RegisterSkills(SkillSlot.Primary, MassacreAxeDef, SeismicCleaveDef);
            RegisterSkills(SkillSlot.Secondary, CalamityBlastDef, CalamitySupernovaDef);
            RegisterSkills(SkillSlot.Utility, ShatterfallDef, RiftStepDef);
            RegisterSkills(SkillSlot.Special, PowerSiphonDef, AbyssalRitualDef);
            ShatterfallDef.interruptPriority = InterruptPriority.PrioritySkill;

            UndyingDef = CreateTalentSkill("TerminusUndying",
                TokenPrefix + "TALENT_UNDYING_NAME", TokenPrefix + "TALENT_UNDYING_DESCRIPTION");
            CrushDef = CreateTalentSkill("TerminusCrush",
                TokenPrefix + "TALENT_CRUSH_NAME", TokenPrefix + "TALENT_CRUSH_DESCRIPTION");
            DecimationDef = CreateTalentSkill("TerminusDecimation",
                TokenPrefix + "TALENT_DECIMATION_NAME", TokenPrefix + "TALENT_DECIMATION_DESCRIPTION");
            SeethingRageDef = CreateTalentSkill("TerminusSeethingRage",
                TokenPrefix + "TALENT_SEETHINGRAGE_NAME", TokenPrefix + "TALENT_SEETHINGRAGE_DESCRIPTION");
            Modules.Skills.AddSkillsToFamily(talent.skillFamily,
                UndyingDef, CrushDef, DecimationDef, SeethingRageDef);
            CrushDef.keywordTokens = KeywordsWithBuiltIns(
                new[] { "KEYWORD_STUNNING", "KEYWORD_WEAK" }, "KEYWORD_HEAVY", "KEYWORD_GROUNDING");
            SeethingRageDef.keywordTokens = Keywords("KEYWORD_RAGE", "KEYWORD_SEETHING");
            UndyingDef.keywordTokens = Keywords("KEYWORD_ABYSSAL_ARMOR", "KEYWORD_UNDYING_VITALITY", "KEYWORD_SIPHON");
            UndyingDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Undying.png");
            CrushDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Crush.png");
            DecimationDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Decimation.png");
            SeethingRageDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_SeethingRage.png");

            bodyPrefab.GetComponent<SkillLocator>().passiveSkill = new SkillLocator.PassiveSkill
            {
                enabled = true,
                skillNameToken = TokenPrefix + "PASSIVE_NAME",
                skillDescriptionToken = TokenPrefix + "PASSIVE_DESCRIPTION",
                keywordToken = TokenPrefix + "KEYWORD_ABYSSAL_PASSIVE",
                icon = passiveIcon
            };
        }

        Sprite LoadVanillaIcon(string path)
        {
            try
            {
                SkillDef skillDef = Addressables.LoadAssetAsync<SkillDef>(path).WaitForCompletion();
                return skillDef ? skillDef.icon : null;
            }
            catch (System.Exception exception)
            {
                Log.Warning($"Could not load icon {path}: {exception.Message}");
                return null;
            }
        }

        static string[] Keywords(params string[] localKeys)
        {
            string[] tokens = new string[localKeys.Length];
            for (int i = 0; i < localKeys.Length; i++)
                tokens[i] = TokenPrefix + localKeys[i];
            return tokens;
        }

        static string[] KeywordsWithBuiltIns(string[] builtIns, params string[] localKeys)
        {
            string[] local = Keywords(localKeys);
            if (builtIns == null || builtIns.Length == 0)
                return local;
            string[] tokens = new string[builtIns.Length + local.Length];
            builtIns.CopyTo(tokens, 0);
            local.CopyTo(tokens, builtIns.Length);
            return tokens;
        }

        SkillDef CreatePrimarySkill(string name, string nameToken, string descToken,
            System.Type stateType, Sprite icon, params string[] keywords)
        {
            SkillDef skill = CreateSkill(name, nameToken, descToken, stateType, "Weapon",
                1, 0f, 0, 0, true, icon);
            skill.cancelSprintingOnActivation = true;
            skill.keywordTokens = Keywords(keywords);
            return skill;
        }

        SkillDef CreateSecondarySkill(string name, string nameToken, string descToken,
            System.Type stateType, float cooldown, Sprite icon, params string[] keywords)
        {
            SkillDef skill = CreateSkill(name, nameToken, descToken, stateType, "Secondary",
                1, cooldown, 1, 1, true, icon);
            skill.cancelSprintingOnActivation = true;
            skill.canceledFromSprinting = false;
            skill.keywordTokens = Keywords(keywords);
            return skill;
        }

        SkillDef CreateUtilitySkill(string name, string nameToken, string descToken,
            System.Type stateType, float cooldown, Sprite icon, params string[] keywords)
        {
            SkillDef skill = CreateSkill(name, nameToken, descToken, stateType, "Utility",
                1, cooldown, 1, 1, true, icon);
            skill.cancelSprintingOnActivation = true;
            // Using one stock must not wipe the recharge progress of the next.
            skill.resetCooldownTimerOnUse = false;
            // One press, one cast: holding must not drain every stock.
            skill.mustKeyPress = true;
            skill.keywordTokens = Keywords(keywords);
            return skill;
        }

        SkillDef CreateSpecialSkill(string name, string nameToken, string descToken,
            System.Type stateType, float cooldown, Sprite icon, bool beginCooldownOnSkillEnd,
            params string[] keywords)
        {
            SkillDef skill = CreateSkill(name, nameToken, descToken, stateType, "Special",
                1, cooldown, 0, 0, true, icon);
            skill.cancelSprintingOnActivation = true;
            // Like Drogoz's Salvo: starting a sprint cancels the channel.
            skill.canceledFromSprinting = true;
            skill.dontAllowPastMaxStocks = true;
            skill.beginSkillCooldownOnSkillEnd = beginCooldownOnSkillEnd;
            // Holding the key must not re-trigger the state.
            skill.mustKeyPress = true;
            skill.keywordTokens = Keywords(keywords);
            return skill;
        }

        SkillDef CreateTalentSkill(string name, string nameToken, string descToken)
        {
            return CreateSkill(name, nameToken, descToken, typeof(TalentState), "Weapon",
                0, 0f, 0, 0, false, null);
        }

        void RegisterSkillTransforms()
        {
            SkillDef primary = TerminusSkillTransforms.Create(MassacreAxeDef,
                "TerminusAbyssalMassacreAxe",
                TokenPrefix + "PRIMARY_EMPOWERED_NAME", TokenPrefix + "PRIMARY_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_FLEETING", "KEYWORD_GROUNDING"));
            TerminusSkillTransforms.Register(MassacreAxeDef, primary);
            SkillDef cleave = TerminusSkillTransforms.Create(SeismicCleaveDef,
                "TerminusAbyssalSeismicCleave",
                TokenPrefix + "CLEAVE_EMPOWERED_NAME", TokenPrefix + "CLEAVE_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_FLEETING", "KEYWORD_GROUNDING", "KEYWORD_HEAVY"));
            TerminusSkillTransforms.Register(SeismicCleaveDef, cleave);
            SkillDef blast = TerminusSkillTransforms.Create(CalamityBlastDef,
                "TerminusAbyssalCalamityBlast",
                TokenPrefix + "SECONDARY_EMPOWERED_NAME", TokenPrefix + "SECONDARY_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_SIPHON", "KEYWORD_ABYSSAL_BURST"));
            TerminusSkillTransforms.Register(CalamityBlastDef, blast);
            SkillDef supernova = TerminusSkillTransforms.Create(CalamitySupernovaDef,
                "TerminusAbyssalCalamitySupernova",
                TokenPrefix + "SUPERNOVA_EMPOWERED_NAME", TokenPrefix + "SUPERNOVA_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_SIPHON", "KEYWORD_ABYSSAL_RUPTURE"));
            TerminusSkillTransforms.Register(CalamitySupernovaDef, supernova);
            SkillDef shatterfall = TerminusSkillTransforms.Create(ShatterfallDef,
                "TerminusAbyssalShatterfall",
                TokenPrefix + "UTILITY_EMPOWERED_NAME", TokenPrefix + "UTILITY_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_HEAVY", "KEYWORD_FLEETING", "KEYWORD_GROUNDING"));
            TerminusSkillTransforms.Register(ShatterfallDef, shatterfall);
            SkillDef rift = TerminusSkillTransforms.Create(RiftStepDef,
                "TerminusAbyssalRiftStep",
                TokenPrefix + "RIFT_EMPOWERED_NAME", TokenPrefix + "RIFT_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_GROUNDING"));
            TerminusSkillTransforms.Register(RiftStepDef, rift);
            SkillDef dismissal = TerminusSkillTransforms.Create(AbyssalRitualDef,
                "TerminusAbyssalDismissal",
                TokenPrefix + "RITUAL_EMPOWERED_NAME", TokenPrefix + "RITUAL_EMPOWERED_DESCRIPTION",
                Keywords("KEYWORD_SIPHON", "KEYWORD_RITUAL_BOONS"));
            TerminusSkillTransforms.Register(AbyssalRitualDef, dismissal);

            TerminusAbyssalEmpowering catalog =
                bodyPrefab ? bodyPrefab.GetComponent<TerminusAbyssalEmpowering>() : null;
            if (!catalog)
                return;
            catalog.primarySkillOverrides = new[] { primary, cleave };
            catalog.secondarySkillOverrides = new[] { blast, supernova };
            catalog.utilitySkillOverrides = new[] { shatterfall, rift };
            catalog.specialSkillOverrides = new[] { dismissal };
        }

        void RegisterSkills(SkillSlot slot, params SkillDef[] skills)
        {
            for (int i = 0; i < skills.Length; i++)
            {
                TerminusSkillDef skill = skills[i] as TerminusSkillDef;
                if (skill)
                    skill.slot = slot;
            }
            switch (slot)
            {
                case SkillSlot.Primary:
                    Modules.Skills.AddPrimarySkills(bodyPrefab, skills);
                    break;
                case SkillSlot.Secondary:
                    Modules.Skills.AddSecondarySkills(bodyPrefab, skills);
                    break;
                case SkillSlot.Utility:
                    Modules.Skills.AddUtilitySkills(bodyPrefab, skills);
                    break;
                case SkillSlot.Special:
                    Modules.Skills.AddSpecialSkills(bodyPrefab, skills);
                    break;
            }
        }

        SkillDef CreateSkill(string name, string nameToken, string descriptionToken,
            System.Type stateType, string machineName, int maxStock, float cooldown,
            int requiredStock, int stockToConsume, bool combatSkill, Sprite icon)
        {
            Modules.SkillDefInfo info = new Modules.SkillDefInfo
            {
                skillName = name,
                skillNameToken = nameToken,
                skillDescriptionToken = descriptionToken,
                skillIcon = icon,
                activationState = new EntityStates.SerializableEntityStateType(stateType),
                activationStateMachineName = machineName,
                interruptPriority = InterruptPriority.Skill,
                baseMaxStock = maxStock,
                baseRechargeInterval = cooldown,
                rechargeStock = 1,
                requiredStock = requiredStock,
                stockToConsume = stockToConsume,
                resetCooldownTimerOnUse = true,
                fullRestockOnAssign = true,
                dontAllowPastMaxStocks = false,
                mustKeyPress = false,
                beginSkillCooldownOnSkillEnd = false,
                isCombatSkill = combatSkill,
                canceledFromSprinting = false,
                cancelSprintingOnActivation = true,
                forceSprintDuringState = false
            };
            return combatSkill
                ? Modules.Skills.CreateSkillDef<TerminusSkillDef>(info)
                : Modules.Skills.CreateSkillDef(info);
        }

        void CreateDisplay()
        {
            GameObject bundledDisplay = assetBundle ? assetBundle.LoadAsset<GameObject>(DisplayName) : null;
            if (bundledDisplay)
            {
                displayPrefab = bundledDisplay;
                CharacterSelectSurvivorPreviewDisplayController bundledPreview =
                    displayPrefab.GetComponent<CharacterSelectSurvivorPreviewDisplayController>();
                if (!bundledPreview)
                    bundledPreview = displayPrefab.AddComponent<CharacterSelectSurvivorPreviewDisplayController>();
                bundledPreview.bodyPrefab = bodyPrefab;
                SetupDisplayModel();
                Log.Message("Using the bundled Terminus display prefab.");
                return;
            }

            Log.Warning("Terminus display prefab missing from the bundle. Using Commando's.");
            GameObject commandoDisplay = Addressables.LoadAssetAsync<GameObject>(
                "RoR2/Base/Commando/CommandoDisplay.prefab").WaitForCompletion();
            if (!commandoDisplay)
                throw new System.InvalidOperationException("Could not load the Commando display.");

            displayPrefab = PrefabAPI.InstantiateClone(commandoDisplay, DisplayName, false);
            CharacterSelectSurvivorPreviewDisplayController preview =
                displayPrefab.GetComponent<CharacterSelectSurvivorPreviewDisplayController>();
            if (preview)
                preview.bodyPrefab = bodyPrefab;
        }

        void SetupDisplayModel()
        {
            Transform model = displayPrefab.transform.Find("TerminusDisplayModel");
            if (!model)
            {
                SkinnedMeshRenderer first = displayPrefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
                model = first ? first.transform : displayPrefab.transform;
            }
            // The loadout display uses the original 2.3 scale, then 30%
            // smaller, so the giant body does not fill the character select.
            // The model prefab is already at body scale. Match the old preview
            // size by multiplying by 0.7 / 1.3.
            model.localScale *= 0.7f / TerminusSeethingRage.BaseSizeMultiplier;

            CharacterModel characterModel = displayPrefab.GetComponentInChildren<CharacterModel>();
            if (!characterModel)
                characterModel = model.gameObject.AddComponent<CharacterModel>();
            characterModel.body = null;
            characterModel.visibility = VisibilityLevel.Visible;
            characterModel.temporaryOverlays.Clear();

            SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length == 0)
                return;
            CharacterModel.RendererInfo[] infos = new CharacterModel.RendererInfo[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                infos[i] = new CharacterModel.RendererInfo
                {
                    renderer = renderers[i],
                    defaultMaterial = renderers[i].sharedMaterial
                        ? renderers[i].sharedMaterial.SetHopooMaterial().ApplyCharacterLook(1.5f)
                        : null,
                    ignoreOverlays = false
                };
            }
            characterModel.baseRendererInfos = infos;

            ModelSkinController skinController = model.GetComponent<ModelSkinController>();
            if (!skinController)
                skinController = model.gameObject.AddComponent<ModelSkinController>();
            Sprite defaultIcon = Modules.Skins.CreatePaletteIcon(
                new Color(0.42f, 0.24f, 0.58f), new Color(0.50f, 0.50f, 0.50f),
                new Color(0.25f, 0.50f, 0.20f), new Color(0.12f, 0.12f, 0.12f));
            SkinDef defaultSkin = Modules.Skins.CreateSkinDef("TerminusDisplayDefault", defaultIcon,
                infos, model.gameObject);
            defaultSkin.nameToken = TokenPrefix + "SKIN_DEFAULT";
            defaultSkin.skinDefParams.meshReplacements = CurrentMeshReplacements(renderers);

            System.Collections.Generic.List<SkinDef> skins =
                new System.Collections.Generic.List<SkinDef> { defaultSkin };
            SkinDef abominable = BuildAbominableSkin(characterModel);
            if (abominable)
                skins.Add(abominable);
            skinController.skins = skins.ToArray();
            Log.Debug("Skins", $"Display skins: {skins.Count}");
        }

        void InitializeCharacterMaster()
        {
            GameObject master = Modules.Prefabs.CloneDopplegangerMaster(bodyPrefab, "TerminusMonsterMaster", "Commando");
            Modules.TerminusAI.Configure(master);
        }

        void RegisterSurvivor()
        {
            survivorDef = ScriptableObject.CreateInstance<SurvivorDef>();
            survivorDef.bodyPrefab = bodyPrefab;
            survivorDef.displayPrefab = displayPrefab;
            survivorDef.primaryColor = new Color(0.55f, 0.75f, 0.45f);
            survivorDef.cachedName = "Terminus";
            survivorDef.displayNameToken = TokenPrefix + "NAME";
            survivorDef.descriptionToken = TokenPrefix + "DESCRIPTION";
            survivorDef.outroFlavorToken = TokenPrefix + "OUTRO_FLAVOR";
            survivorDef.mainEndingEscapeFailureFlavorToken = TokenPrefix + "OUTRO_FAILURE";
            survivorDef.desiredSortPosition = 100f;
            survivorDef.unlockableDef = Modules.TerminusUnlockables.SurvivorUnlockable;
            Modules.Content.AddSurvivorDef(survivorDef);
            Log.Message("Registered the Terminus survivor and skill loadout.");
        }
    }
}
