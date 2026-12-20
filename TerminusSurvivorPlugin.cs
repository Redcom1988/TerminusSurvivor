using BepInEx;
using R2API;
using R2API.Utils;
using System.Security;

[module: UnverifiableCode]

namespace TerminusSurvivor
{
    [BepInDependency("com.bepis.r2api")]
    [BepInDependency("com.bepis.r2api.prefab")]
    [BepInDependency("com.bepis.r2api.language")]
    [BepInDependency(R2API.RecalculateStatsAPI.PluginGUID)]
    [BepInDependency(R2API.SoundAPI.PluginGUID)]
    [BepInDependency(R2API.Networking.NetworkingAPI.PluginGUID)]
    [BepInDependency("com.bepis.r2api.damagetype")]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.EveryoneNeedSameModVersion)]
    [BepInPlugin(MODUID, MODNAME, MODVERSION)]
    public class TerminusSurvivorPlugin : BaseUnityPlugin
    {
        public const string MODUID = "com.Personal.TerminusSurvivor";
        public const string MODNAME = "TerminusSurvivor";
        public const string MODVERSION = "0.13.20";

        // A prefix for name tokens to prevent conflicts.
        public const string DEVELOPER_PREFIX = "TERMINUS";

        public static TerminusSurvivorPlugin instance;

        void Awake()
        {
            instance = this;

            Log.Init(Logger);
            Modules.TerminusConfig.Init();

            Modules.TerminusBuffs.Init();
            Modules.TerminusHooks.Init();
            Modules.TerminusDamageTypes.Init();
            Modules.TerminusEffects.Init();
            Modules.TerminusSounds.Init();
            Modules.Projectiles.Init();
            R2API.Networking.NetworkingAPI.RegisterMessageType<Networking.NetVfxSpawn>();
            R2API.Networking.NetworkingAPI.RegisterMessageType<Networking.NetServerActions>();

            // used when you want to properly set up language folders
            Modules.Language.Init();

            // character initialization
            new Survivors.Terminus.TerminusSurvivor().Initialize();

            // make a content pack and add it. this has to be last
            new Modules.ContentPacks().Initialize();
        }
    }
}
