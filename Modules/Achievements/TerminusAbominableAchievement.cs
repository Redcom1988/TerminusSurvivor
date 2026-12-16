using RoR2;
using RoR2.Achievements;

namespace TerminusSurvivor.Modules.Achievements
{
    // Unlocks the Abominable skin for completing a run as Terminus on Monsoon
    // or higher, Inferno, or any Eclipse tier.
    [RegisterAchievement(TerminusUnlockables.AbominableAchievementIdentifier,
        TerminusUnlockables.AbominableUnlockableIdentifier,
        TerminusUnlockables.SurvivorAchievementIdentifier, 10u, null)]
    public class TerminusAbominableAchievement : BaseAchievement
    {
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex(Survivors.Terminus.TerminusSurvivor.BodyName);
        }

        public override void OnBodyRequirementMet()
        {
            base.OnBodyRequirementMet();
            Run.onClientGameOverGlobal += OnClientGameOverGlobal;
        }

        public override void OnBodyRequirementBroken()
        {
            Run.onClientGameOverGlobal -= OnClientGameOverGlobal;
            base.OnBodyRequirementBroken();
        }

        void OnClientGameOverGlobal(Run run, RunReport runReport)
        {
            if (!runReport.gameEnding || !runReport.gameEnding.isWin)
                return;

            DifficultyIndex difficultyIndex = runReport.ruleBook.FindDifficulty();
            DifficultyDef difficultyDef = DifficultyCatalog.GetDifficultyDef(difficultyIndex);
            if (difficultyDef == null)
                return;

            bool isMonsoonPlus = difficultyDef.countsAsHardMode && difficultyDef.scalingValue >= 3f;
            bool isInferno = difficultyDef.nameToken == "INFERNO_NAME";
            bool isEclipse = difficultyIndex >= DifficultyIndex.Eclipse1 && difficultyIndex <= DifficultyIndex.Eclipse8;
            if (isMonsoonPlus || isInferno || isEclipse)
                Grant();
        }
    }
}
