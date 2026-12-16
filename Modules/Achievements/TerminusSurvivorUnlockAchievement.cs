using RoR2;
using RoR2.Achievements;

namespace TerminusSurvivor.Modules.Achievements
{
    // Unlocks Terminus for any survivor who charges the Teleporter on stage 3
    // or later. This matches the simple "reach stage 3" style unlock used by
    // other custom survivors.
    [RegisterAchievement(TerminusUnlockables.SurvivorAchievementIdentifier,
        TerminusUnlockables.SurvivorUnlockableIdentifier, null, 3u, null)]
    public class TerminusSurvivorUnlockAchievement : BaseAchievement
    {
        public override void OnInstall()
        {
            base.OnInstall();
            TeleporterInteraction.onTeleporterChargedGlobal += OnTeleporterCharged;
        }

        public override void OnUninstall()
        {
            TeleporterInteraction.onTeleporterChargedGlobal -= OnTeleporterCharged;
            base.OnUninstall();
        }

        void OnTeleporterCharged(TeleporterInteraction teleporterInteraction)
        {
            if (!Run.instance || Run.instance.GetType() != typeof(Run))
                return;

            SceneDef sceneDef = SceneCatalog.GetSceneDefForCurrentScene();
            if (sceneDef && sceneDef.stageOrder >= 3)
                Grant();
        }
    }
}
