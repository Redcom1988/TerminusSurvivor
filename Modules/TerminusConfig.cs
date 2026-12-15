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
            UseHudElement = File.Bind("UI", "UseHudElement", true,
                "Show the custom Siphon and charge HUD. When false, the indicators use buff icons only.");
            SiphonDebugOverlay = File.Bind("Debug", "SiphonDebugOverlay", DevBuild,
                "Show a solid yellow sphere and cone lines for the real Power Siphon absorb area while active.");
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

        // Defaults that changed in 0.5.1. Configs written before metadata existed
        // (0.5.1 and older) have no stored baseline, so these are the old values
        // to recognise as "untouched". Keys not listed here keep their current
        // value on the first metadata migration.
        static readonly Dictionary<string, float> LegacyTuningDefaults = new Dictionary<string, float>
        {
            { "BaseHealth", 180f },
            { "HealthPerLevel", 54f },
            { "BaseRegen", 2.5f },
            { "RegenPerLevel", 0.5f },
            { "FleetingRadius", 12f },
            { "AxeRadius", 8f },
            { "AxeHealFractionPerHit", 0.02f },
            { "ComboHealFractionPerHit", 0.03f },
            { "BlastCooldown", 2f },
            { "DecimationBlastHealFraction", 0.0075f },
            { "BlastHealFraction", 0.015f },
            { "DecimationBlastDamageCoefficient", 1.5f },
            { "CrushRadius", 14f },
            { "CrushCooldownPerKill", 1f },
            { "CrushCooldownPerHit", 0.25f },
            { "CrushDamageBonusFraction", 0.25f },
            { "ShatterfallCooldown", 12f },
            { "SiphonDrainPerSecond", 22.5f },
            { "SiphonRefillPerSecond", 6.25f },
            { "ApoptosisPerNormalKill", 3f },
            { "ApoptosisPerEliteKill", 10f },
            { "ApoptosisPerBossKill", 35f },
        };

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
                bool hasMetadata = !string.IsNullOrEmpty(versionEntry.Value);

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

                foreach (FieldInfo field in fields)
                {
                    object newDefault = field.GetValue(null);
                    ConfigEntryBase entry = entries[field.Name];
                    if (!hasMetadata)
                    {
                        // First config with metadata. Replace only values equal to a
                        // known old default; custom values are kept.
                        object oldDefault = newDefault;
                        if (LegacyTuningDefaults.TryGetValue(field.Name, out float legacy) &&
                            field.FieldType == typeof(float))
                            oldDefault = legacy;
                        if (entry.BoxedValue.Equals(oldDefault) && !entry.BoxedValue.Equals(newDefault))
                            entry.BoxedValue = newDefault;
                    }
                    else
                    {
                        ConfigEntryBase stored = BindTuningEntry(DefaultsSection, field, newDefault);
                        // Untouched means current value equals the last recorded default.
                        if (entry.BoxedValue.Equals(stored.BoxedValue))
                            entry.BoxedValue = newDefault;
                    }
                    BindTuningEntry(DefaultsSection, field, newDefault).BoxedValue = newDefault;
                    field.SetValue(null, entry.BoxedValue);
                }

                RemoveOrphanedTuningEntries(fieldNames);
                versionEntry.Value = TerminusSurvivorPlugin.MODVERSION;
                Log.Message($"Bound {fields.Count} tuning values from config (version {versionEntry.Value}).");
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
        static void RemoveOrphanedTuningEntries(HashSet<string> fieldNames)
        {
            try
            {
                PropertyInfo property = typeof(ConfigFile).GetProperty("OrphanedEntries",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Dictionary<ConfigDefinition, string> orphaned =
                    property != null ? property.GetValue(File) as Dictionary<ConfigDefinition, string> : null;
                if (orphaned == null)
                    return;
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
            }
            catch (System.Exception exception)
            {
                Log.Warning("Could not clean old tuning keys: " + exception.Message);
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
