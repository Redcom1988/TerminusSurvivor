using BepInEx.Configuration;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// BepInEx config: one master switch plus one toggle per debug tag.
    /// Read by Log.Debug(tag, message).
    /// </summary>
    internal static class TerminusConfig
    {
        internal static ConfigFile File;

        internal static readonly string[] DebugTags =
        {
            "Abilities", "Passive", "Talents", "Anim", "Audio", "Buffs", "Skins", "Model", "General", "Networking"
        };

        static readonly Dictionary<string, ConfigEntry<bool>> toggles =
            new Dictionary<string, ConfigEntry<bool>>();
        static ConfigEntry<bool> debugEnabled;

        internal static ConfigEntry<bool> UseHudElement;
        internal static ConfigEntry<bool> SiphonDebugOverlay;
        internal static ConfigEntry<bool> TurnAnimations;
        internal static ConfigEntry<bool> RiftStepAirTeleport;
        internal static ConfigEntry<float> HudOffsetX;
        internal static ConfigEntry<float> HudOffsetY;
        internal static ConfigEntry<float> HudPipOffsetX;
        internal static ConfigEntry<float> HudPipOffsetY;
        internal static ConfigEntry<float> HudTextOffsetX;
        internal static ConfigEntry<float> HudTextOffsetY;

        internal static void Init()
        {
            File = new ConfigFile(Path.Combine(BepInEx.Paths.ConfigPath,
                TerminusSurvivorPlugin.MODNAME + ".cfg"), true);
            debugEnabled = File.Bind("Debug", "Enabled", DevBuild,
                "Master switch for debug logging. Each tag below can be turned on separately." +
                (DevBuild ? " Dev build: defaults to on." : string.Empty));
            foreach (string tag in DebugTags)
                toggles[tag] = File.Bind("Debug", tag, DevBuild,
                    "Log " + tag + " debug messages." +
                    (DevBuild ? " Dev build: defaults to on." : string.Empty));
            BindTuning();
            RiftStepAirTeleport = File.Bind(TuningSection, "RiftStepAirTeleport", false,
                "Allow Rift Step to target air points. False: nodes must snap to ground.");
            UseHudElement = File.Bind("UI", "UseHudElement", true,
                "Show the custom Siphon and charge HUD. When false, the indicators use buff icons only.");
            SiphonDebugOverlay = File.Bind("Debug", "SiphonDebugOverlay", DevBuild,
                "Show a solid yellow sphere and cone lines for the real Power Siphon absorb area while active.");
            TurnAnimations = File.Bind("Anim", "TurnAnimations", false,
                "Play the turn_com_l90/r90 in-place turn animations when rotating while standing still. Off by default because the clip looks odd.");
            HudOffsetX = File.Bind("UI", "HudOffsetX", 0f, "Root HUD offset from its default position.");
            HudOffsetY = File.Bind("UI", "HudOffsetY", 0f, "Root HUD offset from its default position.");
            HudPipOffsetX = File.Bind("UI", "HudPipOffsetX", 0f, "Charge pip offset.");
            HudPipOffsetY = File.Bind("UI", "HudPipOffsetY", 0f, "Charge pip offset.");
            HudTextOffsetX = File.Bind("UI", "HudTextOffsetX", 0f, "Percentage text offset.");
            HudTextOffsetY = File.Bind("UI", "HudTextOffsetY", 0f, "Percentage text offset.");
            if (DevBuild)
                Log.Message("Terminus dev build: debug logging defaults to on.");

            System.Text.StringBuilder enabled = new System.Text.StringBuilder();
            if (debugEnabled != null && debugEnabled.Value)
            {
                foreach (string tag in DebugTags)
                {
                    if (toggles[tag].Value)
                        enabled.Append(tag).Append(' ');
                }
            }
            Log.Message("Debug tags enabled: " + (enabled.Length > 0 ? enabled.ToString() : "none"));
        }

        const string TuningSection = "Tuning";
        const string DefaultsSection = "TuningDefaults";
        const string MetaSection = "Meta";

        // Old defaults from earlier releases. Configs written before metadata
        // existed, and configs migrated by 0.6.1 and older, can hold these
        // values without the player ever editing them. Any match is treated
        // as untouched and moved to the current default. Keys that never
        // changed are not listed.
        static readonly Dictionary<string, float[]> HistoricTuningDefaults = new Dictionary<string, float[]>
        {
            { "ApoptosisPerBossKill", new[] { 35f } },
            { "ApoptosisPerEliteKill", new[] { 10f } },
            { "ApoptosisPerNormalKill", new[] { 3f } },
            { "AxeChargeHitsPerSwingCap", new[] { 3f } },
            { "AxeHealFractionPerHit", new[] { 0.02f } },
            { "AxeHealHitsPerSwingCap", new[] { 3f } },
            { "AxeRadius", new[] { 4.5f, 6.5f, 8f } },
            { "AxeCancelWindow", new[] { 0.35f } },
            { "BaseHealth", new[] { 180f } },
            { "BaseMoveSpeed", new[] { 7f } },
            { "BaseRegen", new[] { 1f, 2.5f } },
            { "BlastCooldown", new[] { 2f } },
            { "BlastHealFraction", new[] { 0.005f, 0.01f, 0.015f } },
            { "BlastShotInterval", new[] { 0.075f, 0.1f, 0.125f, 0.15f } },
            { "BlastSpeed", new[] { 180f } },
            { "CameraPivotLift", new[] { 0.9f } },
            { "ComboHealFractionPerHit", new[] { 0.03f } },
            { "CrushCooldownPerHit", new[] { 0.25f } },
            { "CrushCooldownPerKill", new[] { 1f } },
            { "CrushRadius", new[] { 14f } },
            { "DecimationBlastDamageCoefficient", new[] { 1.3f, 1.5f } },
            { "DecimationBlastHealFraction", new[] { 0.006f, 0.0075f, 0.008f, 0.01f, 0.02f } },
            { "DecimationChargeGainMultiplier", new[] { 1.5f, 1.1f } },
            { "DecimationStagger", new[] { 0.075f } },
            { "DecimationTracerProcCoefficient", new[] { 0.5f } },
            { "FleetingRadius", new[] { 6.5f, 12f, 16f, 14f } },
            { "HealthPerLevel", new[] { 54f, 48f } },
            { "ModelGroundOffset", new[] { 0f } },
            { "OverchargeSelfDamageFraction", new[] { 0.016f } },
            { "OverchargeSelfDamageMultiplier", new[] { 2f, 3f } },
            { "ReanimateDelay", new[] { 1f, 2.5f } },
            { "RegenPerLevel", new[] { 0.2f, 0.5f } },
            { "SeethingRageArmorPerPercent", new[] { 0.25f, 0.2f, 20f, 25f, 30f, 45f } },
            { "SeethingRageAttackSpeedPerPercent", new[] { -0.0045f, -0.0025f } },
            { "SeethingRageDamagePerPercent", new[] { 0.005f, 0.5f, 0.6f, 0.8f, 1f, 1.2f } },
            { "SeethingRageMoveSpeedPerPercent", new[] { -0.004f, -0.002f } },
            { "SeethingRageScalePerPercent", new[] { 0.016f, 0.022f, 1f, 1.4667f, 2.2f } },
            { "ShatterfallCooldown", new[] { 12f } },
            { "ShatterfallForwardFactor", new[] { 0.45f } },
            { "ShatterfallMomentumCarry", new[] { 0.75f } },
            { "SiphonAbsorbRadius", new[] { 8f } },
            { "SiphonChargeGainMultiplier", new[] { 0.25f } },
            { "SiphonChargeThresholdFraction", new[] { 0.2f } },
            { "SiphonConeHalfAngle", new[] { 60f } },
            { "SiphonDrainPerSecond", new[] { 22.5f } },
            { "SiphonRefillDelay", new[] { 1f } },
            { "SiphonRefillPerSecond", new[] { 6.25f } },
            { "SiphonVfxScaleMultiplier", new[] { 1f, 1.5f } },
            { "SwingVfxRoll", new[] { 90f } },
            { "UndyingHealthStackCap", new[] { 200f, 500f } },
            { "UndyingHealthFractionPerKillStack", new[] { 0.0025f } },
            { "UndyingStageStackKeepFraction", new[] { 0.5f, 0.75f } },
        };

        // 0.6.1 and older could write metadata without fixing old default
        // values. Run the historic-value repair once for those configs.
        static bool NeedsHistoricRepair(string version)
        {
            if (string.IsNullOrEmpty(version))
                return true;
            System.Version parsed;
            if (!System.Version.TryParse(version, out parsed))
                return false;
            return parsed < new System.Version(0, 6, 2);
        }

        static bool MatchesHistoricDefault(FieldInfo field, object value)
        {
            float[] candidates;
            if (!HistoricTuningDefaults.TryGetValue(field.Name, out candidates))
                return false;
            double current;
            try
            {
                current = System.Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch
            {
                return false;
            }
            for (int i = 0; i < candidates.Length; i++)
            {
                double candidate = candidates[i];
                if (System.Math.Abs(current - candidate) <= 0.00001 * System.Math.Max(1.0, System.Math.Abs(candidate)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Binds every public static tuning field to [Tuning]. [Meta] ConfigVersion
        /// and [TuningDefaults] record the defaults used by the last version.
        /// A new version replaces only untouched defaults. User-edited values and
        /// defaults that did not change are kept. Removed keys are cleaned up.
        /// </summary>
        static void BindTuning()
        {
            bool previousSave = File.SaveOnConfigSet;
            File.SaveOnConfigSet = false;
            try
            {
                ConfigEntry<string> versionEntry = File.Bind(MetaSection, "ConfigVersion", string.Empty,
                    "Last mod version that wrote this config. Used to migrate unchanged tuning defaults.");
                string previousVersion = versionEntry.Value;
                bool hasMetadata = !string.IsNullOrEmpty(previousVersion);
                bool historicRepair = NeedsHistoricRepair(previousVersion);

                List<FieldInfo> fields = new List<FieldInfo>();
                Dictionary<string, ConfigEntryBase> entries = new Dictionary<string, ConfigEntryBase>();
                HashSet<string> fieldNames = new HashSet<string>();
                foreach (FieldInfo field in typeof(TerminusTuning).GetFields(
                    BindingFlags.Public | BindingFlags.Static))
                {
                    if (field.FieldType != typeof(float) && field.FieldType != typeof(int))
                        continue;
                    fields.Add(field);
                    fieldNames.Add(field.Name);
                    ConfigEntryBase entry = BindTuningEntry(field, field.GetValue(null));
                    entries[field.Name] = entry;
                }

                int updated = 0;
                int kept = 0;
                foreach (FieldInfo field in fields)
                {
                    object newDefault = field.GetValue(null);
                    ConfigEntryBase entry = entries[field.Name];
                    object oldValue = entry.BoxedValue;
                    bool matchedStored = false;
                    if (hasMetadata)
                    {
                        ConfigEntryBase stored = BindTuningEntry(DefaultsSection, field, newDefault);
                        // Untouched means current value equals the last recorded default.
                        matchedStored = entry.BoxedValue.Equals(stored.BoxedValue);
                    }
                    if (matchedStored || (historicRepair && MatchesHistoricDefault(field, oldValue)))
                    {
                        entry.BoxedValue = newDefault;
                    }
                    BindTuningEntry(DefaultsSection, field, newDefault).BoxedValue = newDefault;
                    field.SetValue(null, entry.BoxedValue);
                    if (!entry.BoxedValue.Equals(oldValue))
                        updated++;
                    else if (hasMetadata && !matchedStored)
                        kept++;
                }

                int removed = RemoveOrphanedTuningEntries(fieldNames);
                versionEntry.Value = TerminusSurvivorPlugin.MODVERSION;
                Log.Message($"Bound {fields.Count} tuning values from config (version {(hasMetadata ? previousVersion : "none")} -> {versionEntry.Value}, updated {updated}, kept {kept}, removed {removed} old keys).");
            }
            finally
            {
                File.SaveOnConfigSet = previousSave;
                File.Save();
            }
        }

        static ConfigEntryBase BindTuningEntry(FieldInfo field, object defaultValue)
        {
            if (field.FieldType == typeof(float))
                return File.Bind<float>(TuningSection, field.Name, (float)defaultValue, string.Empty);
            return File.Bind<int>(TuningSection, field.Name, (int)defaultValue, string.Empty);
        }

        static ConfigEntryBase BindTuningEntry(string section, FieldInfo field, object defaultValue)
        {
            if (field.FieldType == typeof(float))
                return File.Bind<float>(section, field.Name, (float)defaultValue, string.Empty);
            return File.Bind<int>(section, field.Name, (int)defaultValue, string.Empty);
        }

        /// <summary>
        /// Deletes old [Tuning] and [TuningDefaults] keys that no field owns.
        /// BepInEx keeps unknown keys privately as orphaned entries, so use
        /// reflection and fail quietly if that internal changes.
        /// </summary>
        static int RemoveOrphanedTuningEntries(HashSet<string> fieldNames)
        {
            try
            {
                PropertyInfo property = typeof(ConfigFile).GetProperty("OrphanedEntries",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Dictionary<ConfigDefinition, string> orphaned =
                    property != null ? property.GetValue(File) as Dictionary<ConfigDefinition, string> : null;
                if (orphaned == null)
                    return 0;
                List<ConfigDefinition> remove = new List<ConfigDefinition>();
                foreach (KeyValuePair<ConfigDefinition, string> pair in orphaned)
                {
                    string section = pair.Key.Section;
                    if ((section == TuningSection || section == DefaultsSection) &&
                        !fieldNames.Contains(pair.Key.Key))
                        remove.Add(pair.Key);
                }
                foreach (ConfigDefinition key in remove)
                    orphaned.Remove(key);
                return remove.Count;
            }
            catch (System.Exception exception)
            {
                Log.Warning("Could not clean old tuning keys: " + exception.Message);
                return 0;
            }
        }

        /// <summary>True when the DLL was built with -p:Dev=true.</summary>
        internal static bool DevBuild
        {
            get
            {
#if TERMINUS_DEV
                return true;
#else
                return false;
#endif
            }
        }

        internal static bool IsDebugTagEnabled(string tag)
        {
            if (debugEnabled == null || !debugEnabled.Value)
                return false;
            return toggles.TryGetValue(tag, out ConfigEntry<bool> entry) && entry.Value;
        }
    }
}
