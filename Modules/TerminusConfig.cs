using BepInEx.Configuration;
using System.Collections.Generic;
using System.IO;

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
            "Abilities", "Passive", "Talents", "Anim", "Audio", "Buffs", "Skins", "Model", "General"
        };

        static readonly Dictionary<string, ConfigEntry<bool>> toggles =
            new Dictionary<string, ConfigEntry<bool>>();
        static ConfigEntry<bool> debugEnabled;

        internal static ConfigEntry<bool> UseHudElement;
        internal static ConfigEntry<string> BlastOriginBone;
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
            BlastOriginBone = File.Bind("Visual", "BlastOriginBone", "l_finger1",
                "Bone used as the Calamity Blast origin. Try l_finger0 or skin03a_blades_base if l_hand looks wrong. Falls back to Muzzle, then the aim origin.");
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

        /// <summary>
        /// Binds every public static tuning field to a config entry, using the
        /// field's current value as the default. Changes apply on restart.
        /// </summary>
        static void BindTuning()
        {
            int bound = 0;
            foreach (System.Reflection.FieldInfo field in typeof(TerminusTuning).GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (field.FieldType == typeof(float))
                {
                    float defaultValue = (float)field.GetValue(null);
                    ConfigEntry<float> entry = File.Bind("Tuning", field.Name, defaultValue, string.Empty);
                    field.SetValue(null, entry.Value);
                    bound++;
                }
                else if (field.FieldType == typeof(int))
                {
                    int defaultValue = (int)field.GetValue(null);
                    ConfigEntry<int> entry = File.Bind("Tuning", field.Name, defaultValue, string.Empty);
                    field.SetValue(null, entry.Value);
                    bound++;
                }
            }
            Log.Message($"Bound {bound} tuning values from config.");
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
