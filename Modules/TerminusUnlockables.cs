using RoR2;
using System;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    internal static class TerminusUnlockables
    {
        internal const string SurvivorAchievementIdentifier = "TerminusSurvivorUnlock";
        internal const string SurvivorUnlockableIdentifier = "Characters.TerminusSurvivor.Terminus";
        internal const string AbominableAchievementIdentifier = "TerminusSurvivorAbominable";
        internal const string AbominableUnlockableIdentifier = "Skins.TerminusSurvivor.Abominable";

        internal static UnlockableDef SurvivorUnlockable;
        internal static UnlockableDef AbominableUnlockable;

        internal static void Init()
        {
            if (SurvivorUnlockable)
                return;

            SurvivorUnlockable = Create(SurvivorUnlockableIdentifier,
                Survivors.Terminus.TerminusSurvivor.TokenPrefix + "UNLOCK_SURVIVOR_NAME",
                TerminusIcons.LoadEmbeddedSprite("Ability_Reanimate.png"));
            AbominableUnlockable = Create(AbominableUnlockableIdentifier,
                Survivors.Terminus.TerminusSurvivor.TokenPrefix + "UNLOCK_ABOMINABLE_NAME",
                Skins.CreatePaletteIcon(
                    new Color(0.95f, 0.95f, 0.95f),
                    new Color(0.95f, 0.90f, 0.80f),
                    new Color(0.60f, 0.80f, 1f),
                    new Color(0.15f, 0.15f, 0.15f)));
        }

        static UnlockableDef Create(string identifier, string nameToken, Sprite icon)
        {
            UnlockableDef unlockableDef = ScriptableObject.CreateInstance<UnlockableDef>();
            unlockableDef.cachedName = identifier;
            unlockableDef.nameToken = nameToken;
#pragma warning disable CS0618
            unlockableDef.achievementIcon = icon;
#pragma warning restore CS0618
            Content.AddUnlockableDef(unlockableDef);
            return unlockableDef;
        }
    }
}
