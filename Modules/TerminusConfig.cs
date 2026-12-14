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
            "Abilities", "Passive", "Talents", "Anim", "Audio", "Buffs", "Skins", "General"
        };

        static readonly Dictionary<string, ConfigEntry<bool>> toggles =
            new Dictionary<string, ConfigEntry<bool>>();
        static ConfigEntry<bool> debugEnabled;

        internal static void Init()
        {
            File = new ConfigFile(Path.Combine(BepInEx.Paths.ConfigPath,
                TerminusSurvivorPlugin.MODNAME + ".cfg"), true);
            debugEnabled = File.Bind("Debug", "Enabled", false,
                "Master switch for debug logging. Each tag below can be turned on separately.");
            foreach (string tag in DebugTags)
                toggles[tag] = File.Bind("Debug", tag, false, "Log " + tag + " debug messages.");
        }

        internal static bool IsDebugTagEnabled(string tag)
        {
            if (debugEnabled == null || !debugEnabled.Value)
                return false;
            return toggles.TryGetValue(tag, out ConfigEntry<bool> entry) && entry.Value;
        }
    }
}
