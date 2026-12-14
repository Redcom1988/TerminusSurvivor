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
        internal static ConfigEntry<bool> ShowNecrosisOnHud;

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
            ShowNecrosisOnHud = File.Bind("UI", "ShowNecrosisOnHud", true,
                "Also show the Unfinished Death percentage on the custom HUD.");
            if (DevBuild)
                Log.Message("Terminus dev build: debug logging defaults to on.");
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
