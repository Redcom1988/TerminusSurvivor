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
        public SkillDef UndyingOathDef;
        public SkillDef PowerSiphonDef;
        public SkillDef SiphonParryDef;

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
                "His axe clears crowds, his blast handles flyers and distant targets, and " +
                "<style=cIsUtility>Calamity Charges</style> reward him for mixing the two." +
                "<style=cSub>\r\n\r\n" +
                "< ! > Reanimate: kills build up Apoptosis. When it is full, lethal damage makes him collapse, erupt, and rise again.\r\n\r\n" +
                "< ! > Massacre Axe swings in an aimable arc, forces flyers down, and builds Calamity Charges.\r\n\r\n" +
                "< ! > Calamity Blast spends stored charges to fire extra blasts.\r\n\r\n" +
                "< ! > Shatterfall leaps along your aim and slams down, slowing enemies.\r\n\r\n" +
                "< ! > Power Siphon raises a funnel that absorbs enemy attacks while its Abyssal Energy drains.</style>");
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
                $"Kills build up <style=cIsUtility>Apoptosis</style>. " +
                $"When it is full, lethal damage makes you <style=cIsUtility>collapse</style>, erupt for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.EruptionDamageCoefficient)} damage</style> in " +
                $"{Number(TerminusTuning.EruptionRadius)}m, and rise at " +
                $"<style=cIsHealing>{Percent(TerminusTuning.EruptionHealFraction)} health</style>. " +
                $"With Seething Rage, eruption hits also seed Apoptosis at a reduced rate. " +
                $"Apoptosis carries over between stages. Each revival in a stage makes the next one charge slower.");

            Modules.Language.Add(TokenPrefix + "KEYWORD_APOPTOSIS",
                "<style=cKeywordName>Apoptosis</style><style=cSub>Fills from kills, and from hits with Seething Rage. " +
                "At 100% the next lethal damage is consumed: you collapse, erupt, and revive. " +
                "Apoptosis carries over between stages. Each revival in a stage makes the next one charge slower.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_RAGE",
                "<style=cKeywordName>Rage</style><style=cSub>At 100% Apoptosis, your abilities sacrifice health " +
                $"to deal extra damage for {Number(TerminusTuning.RageDuration)}s based on the health sacrificed. " +
                "This sacrifice ignores armor and damage reduction and cannot kill you.</style>");
            Modules.Language.Add(TokenPrefix + "PRIMARY_NAME", "Massacre Axe");
            Modules.Language.Add(TokenPrefix + "PRIMARY_DESCRIPTION",
                $"<style=cIsDamage>Fleeting</style>. Swing the axe in a " +
                $"{Number(TerminusTuning.AxeRadius)}m aimable arc for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AxeDamageCoefficient)} damage</style> " +
                $"every {Number(TerminusTuning.AxeDuration)}s. Aim up or down to hit flying enemies. " +
                $"Each enemy hit builds <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit)} of a Calamity Charge</style> " +
                $"(up to {TerminusTuning.AxeChargeHitsPerSwingCap} hits per swing) and heals " +
                $"<style=cIsHealing>{Percent(TerminusTuning.AxeHealFractionPerHit)} max health</style> per hit " +
                $"({Percent(TerminusTuning.ComboHealFractionPerHit)} on the faster combo finisher, " +
                $"up to {TerminusTuning.AxeHealHitsPerSwingCap} hits).");
            Modules.Language.Add(TokenPrefix + "CLEAVE_NAME", "Seismic Cleave");
            Modules.Language.Add(TokenPrefix + "CLEAVE_DESCRIPTION",
                $"<style=cIsDamage>Fleeting</style>. Swing the axe twice. The third press always hops forward and slams for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.AxeSlamDamageCoefficient)} damage</style> in " +
                $"<style=cIsDamage>{Number(TerminusTuning.AxeSlamRadius)}m</style>, slowing enemies. " +
                $"Each enemy hit builds <style=cIsUtility>{Percent(TerminusTuning.AxeChargeFractionPerHit)} of a Calamity Charge</style> " +
                $"and heals <style=cIsHealing>{Percent(TerminusTuning.AxeHealFractionPerHit)} max health</style> per hit. " +
                $"Movement is locked during the hop. Same Fleeting rule as Massacre Axe.");
            Modules.Language.Add(TokenPrefix + "KEYWORD_CALAMITY",
                "<style=cKeywordName>Calamity Charges</style><style=cSub>Each charge fuels one extra Calamity Blast shot, " +
                "adds damage and blast radius to Calamity Supernova and Siphon Parry, or becomes a charge for Undying Oath. " +
                "Built by Axe hits, Shatterfall hits, and Power Siphon absorbing attacks.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_FLEETING",
                $"<style=cKeywordName>Fleeting</style><style=cSub><style=cIsDamage>Attack speed</style> increases " +
                $"<style=cIsDamage>skill damage</style> instead, at " +
                $"<style=cIsDamage>{Percent(TerminusTuning.FleetingAttackSpeedToDamageFraction)}</style> effectiveness.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_GROUNDING",
                $"<style=cKeywordName>Grounding</style><style=cSub>Drags enemies toward the ground. Axe hits and Shatterfall Ground for " +
                $"{Number(TerminusTuning.GroundingDuration)}s in a tall {Number(TerminusTuning.FleetingRadius)}m x {Number(TerminusTuning.FleetingHeight)}m area; " +
                $"Undying Oath's rise Grounds for {Number(TerminusTuning.UndyingOathPulseGroundDuration)}s in {Number(TerminusTuning.UndyingOathPulseRadius)}m. " +
                $"Normal enemies are pulled down quickly (up to {Number(TerminusTuning.GroundingNormalDownSpeed)} m/s); bosses more slowly " +
                $"(up to {Number(TerminusTuning.GroundingBossDownSpeed)} m/s). Grounded enemies are unaffected unless they jump or fly. " +
                "All areas scale with size.</style>");

            Modules.Language.Add(TokenPrefix + "KEYWORD_SIPHON",
                "<style=cKeywordName>Abyssal Energy</style><style=cSub>Finite resource used for certain abilities. " +
                "Capacity and recharge increased from sources that increase special stock.</style>");
            Modules.Language.Add(TokenPrefix + "SECONDARY_NAME", "Calamity Blast");
            Modules.Language.Add(TokenPrefix + "SECONDARY_DESCRIPTION",
                $"Fire a hitscan blast for <style=cIsDamage>{Percent(TerminusTuning.BlastDamageCoefficient)} damage</style>, " +
                $"plus one extra shot per stored <style=cIsUtility>Calamity Charge</style>, one at a time. " +
                $"Each direct hit restores {Number(TerminusTuning.BlastMeterRefundPoints)} <style=cIsUtility>Abyssal Energy</style> " +
                $"and heals <style=cIsHealing>{Percent(TerminusTuning.BlastHealFraction)} max health</style>. " +
                $"{Number(TerminusTuning.BlastCooldown)}s cooldown.");
            Modules.Language.Add(TokenPrefix + "SUPERNOVA_NAME", "Calamity Supernova");
            Modules.Language.Add(TokenPrefix + "SUPERNOVA_DESCRIPTION",
                $"Fire one huge plasma orb that explodes on impact for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.SupernovaDamageCoefficient)} damage</style> " +
                $"in a <style=cIsDamage>{Number(TerminusTuning.SupernovaBaseRadius)}m blast</style>. " +
                $"Spends all stored <style=cIsUtility>Calamity Charges</style>. Each charge adds " +
                $"<style=cIsDamage>{Percent(TerminusTuning.SupernovaDamagePerCharge)} damage</style> and " +
                $"<style=cIsDamage>{Number(TerminusTuning.SupernovaRadiusPerCharge)}m blast radius</style>. " +
                $"The blast radius also scales with size. Enemy hits heal " +
                $"<style=cIsHealing>{Percent(TerminusTuning.BlastHealFraction)} max health</style> and restore " +
                $"{Number(TerminusTuning.BlastMeterRefundPoints)} <style=cIsUtility>Abyssal Energy</style>. " +
                $"{Number(TerminusTuning.SupernovaCooldown)}s cooldown.");

            Modules.Language.Add(TokenPrefix + "UTILITY_NAME", "Shatterfall");
            Modules.Language.Add(TokenPrefix + "UTILITY_DESCRIPTION",
                $"<style=cIsDamage>Fleeting</style>. <style=cIsDamage>Heavy</style>. Leap along your aim and slam for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.ShatterfallDamageCoefficient)} damage</style> " +
                $"in {Number(TerminusTuning.ShatterfallImpactRadius)}m, <style=cIsUtility>slowing</style> enemies. " +
                $"A fault line extends forward, dealing 50% damage and slowing enemies. " +
                $"Heals <style=cIsHealing>{Percent(TerminusTuning.ShatterfallHealFractionPerHit)} max health</style> " +
                $"per enemy hit by the slam or fault line, up to {TerminusTuning.ShatterfallHealHitCap} hits. " +
                $"Builds a Calamity Charge per enemy hit, up to {TerminusTuning.ShatterfallChargeHitsPerCastCap} per cast. " +
                $"The slam hits harder and wider the faster you fall, with no damage cap.");

            Modules.Language.Add(TokenPrefix + "OATH_NAME", "Undying Oath");
            Modules.Language.Add(TokenPrefix + "OATH_DESCRIPTION",
                $"Hold Utility to kneel for up to <style=cIsUtility>{Number(TerminusTuning.UndyingOathMaxDuration)}s</style> " +
                $"in {Mathf.FloorToInt(TerminusTuning.UndyingOathMaxDuration / Mathf.Max(0.05f, TerminusTuning.UndyingOathRewardInterval))} segments. " +
                $"You cannot move, turn, or attack, take <style=cIsHealing>{Percent(1f - TerminusTuning.UndyingOathDamageReduction)} less damage</style>, " +
                $"and cannot be stunned or knocked back. Release after " +
                $"<style=cIsUtility>{Number(TerminusTuning.UndyingOathMinDuration)}s</style> to rise early. Each completed second knelt instantly heals " +
                $"<style=cIsHealing>{Percent(TerminusTuning.UndyingOathHealPerInterval)} max health</style>, grants " +
                $"<style=cIsUtility>{Percent(TerminusTuning.UndyingOathChargeFractionPerInterval)} of a Calamity Charge</style>, and grants one " +
                $"<style=cIsUtility>Oath</style> stack for {Number(TerminusTuning.UndyingOathBuffDuration)}s. " +
                $"On rising, ground enemies within <style=cIsDamage>{Number(TerminusTuning.UndyingOathPulseRadius)}m</style> for " +
                $"<style=cIsUtility>{Number(TerminusTuning.UndyingOathPulseGroundDuration)}s</style>. " +
                $"With Crush, the rise becomes a <style=cIsDamage>{Number(TerminusTuning.CrushRadius)}m damaging slam</style> that " +
                $"<style=cIsDamage>Stuns</style> enemies and sends shockwaves. " +
                $"{Number(TerminusTuning.UndyingOathCooldown)}s cooldown starting after the kneel.");

            Modules.Language.Add(TokenPrefix + "KEYWORD_OATH",
                $"<style=cKeywordName>Oath</style><style=cSub>Each Oath stack grants " +
                $"<style=cIsUtility>+{Percent(TerminusTuning.UndyingOathAttackSpeedPerStack)} attack speed</style> " +
                $"(not converted by Fleeting) and <style=cIsHealing>{Percent(TerminusTuning.UndyingOathDamageReductionPerStack)} damage reduction</style> " +
                $"for {Number(TerminusTuning.UndyingOathBuffDuration)}s. Stacks up to " +
                $"{Mathf.FloorToInt(TerminusTuning.UndyingOathMaxDuration / Mathf.Max(0.05f, TerminusTuning.UndyingOathRewardInterval))} times.</style>");

            Modules.Language.Add(TokenPrefix + "SPECIAL_NAME", "Power Siphon");
            Modules.Language.Add(TokenPrefix + "SPECIAL_DESCRIPTION",
                "Raise a funnel that absorbs attacks from the front while draining " +
                "<style=cIsUtility>Abyssal Energy</style>. " +
                "Pushes nearby enemies back on activation and taunts nearby enemies in front to attack you. " +
                $"Absorbed damage builds <style=cIsUtility>Calamity Charges</style>. " +
                $"Requires at least <style=cIsUtility>{Number(TerminusTuning.SiphonMinToRaisePoints)}</style> Abyssal Energy to raise.");
            Modules.Language.Add(TokenPrefix + "SIPHONPARRY_NAME", "Siphon Parry");
            Modules.Language.Add(TokenPrefix + "SIPHONPARRY_DESCRIPTION",
                $"Spend all <style=cIsUtility>Abyssal Energy</style> (needs " +
                $"{Number(TerminusTuning.SiphonMinToRaisePoints)}) to raise the Siphon funnel for " +
                $"<style=cIsUtility>{Number(TerminusTuning.SiphonParryBaseWindow)}s</style>, plus " +
                $"<style=cIsUtility>{Number(TerminusTuning.SiphonParryWindowPerExtraMeter)}s</style> per extra energy point above " +
                $"{Number(TerminusTuning.SiphonMinToRaisePoints)}. Frontal ranged attacks are blocked and build " +
                $"<style=cIsUtility>Calamity Charges</style> at " +
                $"<style=cIsUtility>{Number(TerminusTuning.SiphonParryChargeGainMultiplier)}x</style> Power Siphon's rate. " +
                $"When the window ends, release a blast that spends all charges for " +
                $"<style=cIsDamage>{Percent(TerminusTuning.SiphonParryBaseDamageCoefficient)} damage</style> in " +
                $"<style=cIsDamage>{Number(TerminusTuning.SiphonParryBaseRadius)}m</style>, plus " +
                $"<style=cIsDamage>{Percent(TerminusTuning.SiphonParryDamagePerCharge)} damage</style> and " +
                $"<style=cIsDamage>{Number(TerminusTuning.SiphonParryRadiusPerCharge)}m radius</style> per charge. " +
                $"Each blocked hit adds +{Percent(TerminusTuning.SiphonParryBonusChargeFraction)} of a Calamity Charge. " +
                $"{Number(TerminusTuning.SiphonParryCooldown)}s cooldown.");

            Modules.Language.Add(TokenPrefix + "TALENT", "Talent");
            Modules.Language.Add(TokenPrefix + "KEYWORD_ABYSSAL_ARMOR",
                "<style=cKeywordName>Abyssal Armor</style><style=cSub>Each held Calamity Charge grants " +
                $"<style=cIsHealing>{Number(TerminusTuning.UndyingArmorPerCharge)} armor</style>. " +
                $"Charges past {TerminusTuning.MaxCharges} give " +
                $"{Percent(TerminusTuning.ChargeBeyondCapFactor)} as much armor. " +
                "Each held charge also improves Power Siphon: " +
                $"<style=cIsUtility>+{Percent(TerminusTuning.UndyingSiphonChargeGainMultiplier - 1f)} Calamity Charge gain</style>, " +
                $"<style=cIsUtility>{Percent(TerminusTuning.UndyingSiphonDrainMultiplier - 1f)} Abyssal Energy drain</style>, " +
                $"and <style=cIsUtility>+{Percent(TerminusTuning.UndyingSiphonRefillMultiplierPerCharge)} refill per charge</style>.</style>");
            Modules.Language.Add(TokenPrefix + "KEYWORD_UNDYING_VITALITY",
                "<style=cKeywordName>Undying Vitality</style><style=cSub>Each stack grants " +
                $"<style=cIsHealing>+{Percent(TerminusTuning.UndyingHealthFractionPerKillStack)} base max health</style> " +
                $"(max {TerminusTuning.UndyingHealthStackCap} stacks). " +
                $"Kills grant {TerminusTuning.UndyingEliteKillStacks} stacks for elites, " +
                $"{TerminusTuning.UndyingBossKillStacks} for bosses, or 1 for normal enemies. " +
                $"At a new stage, {Percent(TerminusTuning.UndyingStageStackKeepFraction)} of that stage's stacks become permanent.</style>");
            Modules.Language.Add(TokenPrefix + "TALENT_UNDYING_NAME", "Undying");
            Modules.Language.Add(TokenPrefix + "TALENT_UNDYING_DESCRIPTION",
                "Held <style=cIsUtility>Calamity Charges</style> grant <style=cIsHealing>Abyssal Armor</style> " +
                "and improve <style=cIsUtility>Abyssal Energy</style> for Power Siphon. " +
                "Kills grant <style=cIsUtility>Undying Vitality</style> stacks. " +
                "Vitality stacks persist through Reanimate.");
            Modules.Language.Add(TokenPrefix + "TALENT_CRUSH_NAME", "Crush");
            Modules.Language.Add(TokenPrefix + "TALENT_CRUSH_DESCRIPTION",
                $"Shatterfall becomes a <style=cIsDamage>{Number(TerminusTuning.CrushRadius)}m slam</style> with no fault line, " +
                $"dealing {Percent(TerminusTuning.CrushDamageMultiplier - 1f)} more damage and growing wider with fall speed and size. " +
                $"It pulls enemies inward, launches them upward, and <style=cIsDamage>Stuns</style> them for " +
                $"<style=cIsDamage>{Number(TerminusTuning.CrushStun)} seconds</style>. " +
                $"Enemies immune to stun are <style=cIsUtility>Weakened</style> for " +
                $"<style=cIsUtility>{Number(TerminusTuning.CrushWeakenDuration)} seconds</style> instead. " +
                $"Two shockwaves follow the slam, dealing extra damage and knockback. " +
                $"Undying Oath's rise also becomes a damaging slam that Stuns and sends shockwaves.");
            Modules.Language.Add(TokenPrefix + "TALENT_DECIMATION_NAME", "Decimation");
            Modules.Language.Add(TokenPrefix + "TALENT_DECIMATION_DESCRIPTION",
                $"Blast fires <style=cIsDamage>{TerminusTuning.DecimationTracersPerShot} projectiles per shot at " +
                $"{Percent(TerminusTuning.DecimationBlastDamageCoefficient)} damage</style> each, staggered. " +
                $"They explode on enemies or terrain in a <style=cIsDamage>{Number(TerminusTuning.DecimationBlastRadius)}m base radius</style> (scaled by size) " +
                $"and heal <style=cIsHealing>{Percent(TerminusTuning.DecimationBlastHealFraction)} max health</style> on hit. " +
                $"Supernova fires <style=cIsDamage>{TerminusTuning.SupernovaDecimationProjectiles} projectiles</style> per cast at " +
                $"{Percent(TerminusTuning.SupernovaDecimationProjectileScale)} damage</style> each, staggered. " +
                $"At 0 charges, Calamity Charge gain is <style=cIsUtility>{Percent(TerminusTuning.DecimationChargeGainMultiplier - 1f)} higher</style>, " +
                $"fading to normal as charges fill.");
            Modules.Language.Add(TokenPrefix + "KEYWORD_SEETHING",
                $"<style=cKeywordName>Seething</style><style=cSub>Each Apoptosis percent grants " +
                $"<style=cIsHealing>{Number(TerminusTuning.SeethingRageArmorPerPercent)} armor</style>, " +
                $"<style=cIsDamage>+{Percent(TerminusTuning.SeethingRageDamagePerPercent)} attack damage</style>, " +
                $"<style=cIsUtility>{Percent(TerminusTuning.SeethingRageMoveSpeedPerPercent)} move speed</style>, " +
                $"<style=cIsUtility>{Percent(TerminusTuning.SeethingRageAttackSpeedPerPercent)} attack speed</style>, " +
                $"and <style=cIsHealth>+{Number(TerminusTuning.SeethingRageScalePerPercent)} scale</style>.</style>");
            Modules.Language.Add(TokenPrefix + "TALENT_SEETHINGRAGE_NAME", "Seething Rage");
            Modules.Language.Add(TokenPrefix + "TALENT_SEETHINGRAGE_DESCRIPTION",
                "<style=cIsUtility>Rage</style>. <style=cIsUtility>Seething</style>. " +
                "Axe and ability hits, and kills, build up <style=cIsUtility>Apoptosis</style>. " +
                "As it rises, <style=cIsUtility>Seething</style> makes you larger, bulkier, and stronger. " +
                "At 100% Apoptosis, <style=cIsUtility>Rage</style> makes abilities sacrifice health for extra damage. " +
                "Your increased size also scales your ability areas, fault line, and Siphon range.");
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
            Modules.Content.AddEntityState(typeof(SiphonParry));
            Modules.Content.AddEntityState(typeof(UndyingOath));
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
            if (!bodyPrefab.GetComponent<TerminusSiphonMeter>())
                bodyPrefab.AddComponent<TerminusSiphonMeter>();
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

            MassacreAxeDef = CreateSkill("TerminusMassacreAxe",
                TokenPrefix + "PRIMARY_NAME", TokenPrefix + "PRIMARY_DESCRIPTION",
                typeof(MassacreAxe), "Weapon", 1, 0f, 0, 0, true, primaryIcon);
            MassacreAxeDef.cancelSprintingOnActivation = true;
            MassacreAxeDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_FLEETING", TokenPrefix + "KEYWORD_CALAMITY", TokenPrefix + "KEYWORD_GROUNDING" };

            SeismicCleaveDef = CreateSkill("TerminusSeismicCleave",
                TokenPrefix + "CLEAVE_NAME", TokenPrefix + "CLEAVE_DESCRIPTION",
                typeof(SeismicCleave), "Weapon", 1, 0f, 0, 0, true, primaryIcon);
            SeismicCleaveDef.cancelSprintingOnActivation = true;
            SeismicCleaveDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_FLEETING", TokenPrefix + "KEYWORD_CALAMITY", TokenPrefix + "KEYWORD_GROUNDING" };

            CalamityBlastDef = CreateSkill("TerminusCalamityBlast",
                TokenPrefix + "SECONDARY_NAME", TokenPrefix + "SECONDARY_DESCRIPTION",
                typeof(CalamityBlast), "Secondary", 1, TerminusTuning.BlastCooldown, 1, 1, true, secondaryIcon);
            CalamityBlastDef.cancelSprintingOnActivation = true;
            CalamityBlastDef.canceledFromSprinting = false;
            CalamityBlastDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_CALAMITY", TokenPrefix + "KEYWORD_SIPHON" };

            CalamitySupernovaDef = CreateSkill("TerminusCalamitySupernova",
                TokenPrefix + "SUPERNOVA_NAME", TokenPrefix + "SUPERNOVA_DESCRIPTION",
                typeof(CalamitySupernova), "Secondary", 1, TerminusTuning.SupernovaCooldown, 1, 1, true, secondaryIcon);
            CalamitySupernovaDef.cancelSprintingOnActivation = true;
            CalamitySupernovaDef.canceledFromSprinting = false;
            CalamitySupernovaDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_CALAMITY", TokenPrefix + "KEYWORD_SIPHON" };

            ShatterfallDef = CreateSkill("TerminusShatterfall",
                TokenPrefix + "UTILITY_NAME", TokenPrefix + "UTILITY_DESCRIPTION",
                typeof(Shatterfall), "Utility", 1, TerminusTuning.ShatterfallCooldown, 1, 1, true, utilityIcon);
            ShatterfallDef.cancelSprintingOnActivation = false;
            // Using one stock must not wipe the recharge progress of the next.
            ShatterfallDef.resetCooldownTimerOnUse = false;
            // One press, one leap: holding must not drain every stock.
            ShatterfallDef.mustKeyPress = true;
            ShatterfallDef.keywordTokens = new[] { "KEYWORD_AGILE", "KEYWORD_HEAVY", TokenPrefix + "KEYWORD_FLEETING", TokenPrefix + "KEYWORD_GROUNDING" };

            UndyingOathDef = CreateSkill("TerminusUndyingOath",
                TokenPrefix + "OATH_NAME", TokenPrefix + "OATH_DESCRIPTION",
                typeof(UndyingOath), "Utility", 1, TerminusTuning.UndyingOathCooldown, 1, 1, true, utilityIcon);
            UndyingOathDef.cancelSprintingOnActivation = false;
            UndyingOathDef.resetCooldownTimerOnUse = false;
            // Cooldown starts after the kneel ends, like Drogoz Salvo overcharge.
            UndyingOathDef.beginSkillCooldownOnSkillEnd = true;
            UndyingOathDef.mustKeyPress = true;
            UndyingOathDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_CALAMITY", TokenPrefix + "KEYWORD_OATH", TokenPrefix + "KEYWORD_GROUNDING" };

            PowerSiphonDef = CreateSkill("TerminusPowerSiphon",
                TokenPrefix + "SPECIAL_NAME", TokenPrefix + "SPECIAL_DESCRIPTION",
                typeof(PowerSiphon), "Special", 1, 1f, 0, 0, true, specialIcon);
            PowerSiphonDef.cancelSprintingOnActivation = true;
            // Like Drogoz's Salvo: starting a sprint cancels the channel.
            PowerSiphonDef.canceledFromSprinting = true;
            PowerSiphonDef.dontAllowPastMaxStocks = true;
            PowerSiphonDef.beginSkillCooldownOnSkillEnd = true;
            // Holding the key must not re-trigger the state (sound and VFX spam).
            PowerSiphonDef.mustKeyPress = true;
            PowerSiphonDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_SIPHON" };

            SiphonParryDef = CreateSkill("TerminusSiphonParry",
                TokenPrefix + "SIPHONPARRY_NAME", TokenPrefix + "SIPHONPARRY_DESCRIPTION",
                typeof(SiphonParry), "Special", 1, TerminusTuning.SiphonParryCooldown, 1, 1, true, specialIcon);
            SiphonParryDef.cancelSprintingOnActivation = true;
            SiphonParryDef.canceledFromSprinting = true;
            SiphonParryDef.mustKeyPress = true;
            SiphonParryDef.keywordTokens = new[] { TokenPrefix + "KEYWORD_SIPHON", TokenPrefix + "KEYWORD_CALAMITY" };

            Modules.Skills.AddPrimarySkills(bodyPrefab, MassacreAxeDef, SeismicCleaveDef);
            Modules.Skills.AddSecondarySkills(bodyPrefab, CalamityBlastDef, CalamitySupernovaDef);
            Modules.Skills.AddUtilitySkills(bodyPrefab, ShatterfallDef, UndyingOathDef);
            Modules.Skills.AddSpecialSkills(bodyPrefab, PowerSiphonDef, SiphonParryDef);

            ((TerminusSkillDef)MassacreAxeDef).slot = SkillSlot.Primary;
            ((TerminusSkillDef)SeismicCleaveDef).slot = SkillSlot.Primary;
            ((TerminusSkillDef)CalamityBlastDef).slot = SkillSlot.Secondary;
            ((TerminusSkillDef)CalamitySupernovaDef).slot = SkillSlot.Secondary;
            ((TerminusSkillDef)ShatterfallDef).slot = SkillSlot.Utility;
            ((TerminusSkillDef)UndyingOathDef).slot = SkillSlot.Utility;
            ((TerminusSkillDef)PowerSiphonDef).slot = SkillSlot.Special;
            ((TerminusSkillDef)SiphonParryDef).slot = SkillSlot.Special;
            ShatterfallDef.interruptPriority = InterruptPriority.PrioritySkill;

            UndyingDef = CreateSkill("TerminusUndying",
                TokenPrefix + "TALENT_UNDYING_NAME", TokenPrefix + "TALENT_UNDYING_DESCRIPTION",
                typeof(TalentState), "Weapon", 0, 0f, 0, 0, false, null);
            CrushDef = CreateSkill("TerminusCrush",
                TokenPrefix + "TALENT_CRUSH_NAME", TokenPrefix + "TALENT_CRUSH_DESCRIPTION",
                typeof(TalentState), "Weapon", 0, 0f, 0, 0, false, null);
            DecimationDef = CreateSkill("TerminusDecimation",
                TokenPrefix + "TALENT_DECIMATION_NAME", TokenPrefix + "TALENT_DECIMATION_DESCRIPTION",
                typeof(TalentState), "Weapon", 0, 0f, 0, 0, false, null);
            SeethingRageDef = CreateSkill("TerminusSeethingRage",
                TokenPrefix + "TALENT_SEETHINGRAGE_NAME", TokenPrefix + "TALENT_SEETHINGRAGE_DESCRIPTION",
                typeof(TalentState), "Weapon", 0, 0f, 0, 0, false, null);
            Modules.Skills.AddSkillsToFamily(talent.skillFamily,
                UndyingDef, CrushDef, DecimationDef, SeethingRageDef);
            CrushDef.keywordTokens = new[] { "KEYWORD_HEAVY", "KEYWORD_STUNNING", "KEYWORD_WEAK", TokenPrefix + "KEYWORD_GROUNDING" };
            SeethingRageDef.keywordTokens = new[]
            {
                TokenPrefix + "KEYWORD_RAGE", TokenPrefix + "KEYWORD_SEETHING"
            };
            UndyingDef.keywordTokens = new[]
            {
                TokenPrefix + "KEYWORD_ABYSSAL_ARMOR", TokenPrefix + "KEYWORD_UNDYING_VITALITY"
            };
            UndyingDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Undying.png");
            CrushDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Crush.png");
            DecimationDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_Decimation.png");
            SeethingRageDef.icon = Modules.TerminusIcons.LoadEmbeddedSprite("Talent_Terminus_SeethingRage.png");

            bodyPrefab.GetComponent<SkillLocator>().passiveSkill = new SkillLocator.PassiveSkill
            {
                enabled = true,
                skillNameToken = TokenPrefix + "PASSIVE_NAME",
                skillDescriptionToken = TokenPrefix + "PASSIVE_DESCRIPTION",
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
