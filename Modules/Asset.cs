using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    internal static class Asset
    {
        static readonly Dictionary<string, AssetBundle> loadedBundles = new Dictionary<string, AssetBundle>();

        internal static AssetBundle LoadAssetBundle(string bundleName)
        {
            if (loadedBundles.TryGetValue(bundleName, out AssetBundle cached))
                return cached;

            AssetBundle assetBundle = null;
            try
            {
                string pluginDirectory = Path.GetDirectoryName(TerminusSurvivorPlugin.instance.Info.Location);
                string bundlePath = Path.Combine(pluginDirectory, "AssetBundles", bundleName);
                if (!File.Exists(bundlePath))
                    bundlePath = Path.Combine(pluginDirectory, bundleName);
                if (!File.Exists(bundlePath))
                {
                    Log.Warning("Asset bundle is missing: " + bundlePath);
                    loadedBundles[bundleName] = null;
                    return null;
                }
                assetBundle = AssetBundle.LoadFromFile(bundlePath);
            }
            catch (System.Exception exception)
            {
                Log.Error($"Error loading asset bundle {bundleName}: {exception}");
            }

            loadedBundles[bundleName] = assetBundle;
            return assetBundle;
        }
    }
}
