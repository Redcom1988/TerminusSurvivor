using RoR2;
using RoR2.CharacterAI;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    // Replaces the Commando AI drivers copied from CommandoMonsterMaster
    // with drivers that match the Terminus kit.
    internal static class TerminusAI
    {
        internal static void Configure(GameObject masterPrefab)
        {
            if (!masterPrefab)
                return;

            AISkillDriver[] oldDrivers = masterPrefab.GetComponents<AISkillDriver>();
            for (int i = 0; i < oldDrivers.Length; i++)
            {
                if (oldDrivers[i])
                    Object.DestroyImmediate(oldDrivers[i]);
            }

            BaseAI baseAI = masterPrefab.GetComponent<BaseAI>();
            if (!baseAI)
                baseAI = masterPrefab.AddComponent<BaseAI>();
            baseAI.aimVectorDampTime = 0.08f;
            baseAI.aimVectorMaxSpeed = 360f;

            // Highest priority first. A driver that cannot run falls through to the next.
            Survivors.Terminus.TerminusSurvivor survivor = Survivors.Terminus.TerminusSurvivor.instance;

            AISkillDriver shatterfall = AddDriver(masterPrefab, "TerminusShatterfall", SkillSlot.Utility,
                minDistance: 5f, maxDistance: 22f,
                movement: AISkillDriver.MovementType.ChaseMoveTarget,
                aim: AISkillDriver.AimType.AtCurrentEnemy,
                button: AISkillDriver.ButtonPressType.PressOnce,
                requireReady: true, requiresLoS: true);
            if (survivor != null && survivor.ShatterfallDef != null)
                shatterfall.requiredSkill = survivor.ShatterfallDef;

            AISkillDriver blast = AddDriver(masterPrefab, "TerminusCalamityBlast", SkillSlot.Secondary,
                minDistance: 5f, maxDistance: 45f,
                movement: AISkillDriver.MovementType.ChaseMoveTarget,
                aim: AISkillDriver.AimType.AtCurrentEnemy,
                button: AISkillDriver.ButtonPressType.PressOnce,
                requireReady: true, requiresLoS: true);
            if (survivor != null && survivor.CalamityBlastDef != null)
                blast.requiredSkill = survivor.CalamityBlastDef;

            // Defensive channel: hold Siphon only when Terminus is hurt and an
            // enemy is in mid range. Do not gate it on the target's health.
            AISkillDriver siphon = AddDriver(masterPrefab, "TerminusPowerSiphon", SkillSlot.Special,
                minDistance: 4f, maxDistance: 25f,
                movement: AISkillDriver.MovementType.StrafeMovetarget,
                aim: AISkillDriver.AimType.AtCurrentEnemy,
                button: AISkillDriver.ButtonPressType.Hold,
                requireReady: true, requiresLoS: true,
                maxHealthFraction: 0.8f);
            if (survivor != null && survivor.PowerSiphonDef != null)
                siphon.requiredSkill = survivor.PowerSiphonDef;

            // Melee only. If the enemy is farther away, the chase driver runs.
            AISkillDriver primary = AddDriver(masterPrefab, "TerminusPrimary", SkillSlot.Primary,
                minDistance: 0f, maxDistance: 6.5f,
                movement: AISkillDriver.MovementType.ChaseMoveTarget,
                aim: AISkillDriver.AimType.AtCurrentEnemy,
                button: AISkillDriver.ButtonPressType.Hold,
                requireReady: false, requiresLoS: true);
            primary.noRepeat = false;

            AISkillDriver chase = AddDriver(masterPrefab, "TerminusChase", SkillSlot.None,
                minDistance: 0f, maxDistance: float.PositiveInfinity,
                movement: AISkillDriver.MovementType.ChaseMoveTarget,
                aim: AISkillDriver.AimType.AtMoveTarget,
                button: AISkillDriver.ButtonPressType.Abstain,
                requireReady: false, requiresLoS: false);
            chase.moveInputScale = 1f;
            chase.noRepeat = false;
        }

        static AISkillDriver AddDriver(GameObject masterPrefab, string name, SkillSlot slot,
            float minDistance, float maxDistance, AISkillDriver.MovementType movement,
            AISkillDriver.AimType aim, AISkillDriver.ButtonPressType button,
            bool requireReady, bool requiresLoS,
            float minHealthFraction = float.NegativeInfinity,
            float maxHealthFraction = float.PositiveInfinity,
            float minTargetHealthFraction = float.NegativeInfinity,
            float maxTargetHealthFraction = float.PositiveInfinity)
        {
            AISkillDriver driver = masterPrefab.AddComponent<AISkillDriver>();
            driver.customName = name;
            driver.skillSlot = slot;
            driver.minDistance = minDistance;
            driver.maxDistance = maxDistance;
            driver.movementType = movement;
            driver.aimType = aim;
            driver.buttonPressType = button;
            driver.requireSkillReady = requireReady;
            driver.selectionRequiresTargetLoS = requiresLoS;
            driver.activationRequiresTargetLoS = requiresLoS;
            driver.minUserHealthFraction = minHealthFraction;
            driver.maxUserHealthFraction = maxHealthFraction;
            driver.minTargetHealthFraction = minTargetHealthFraction;
            driver.maxTargetHealthFraction = maxTargetHealthFraction;
            driver.moveTargetType = AISkillDriver.TargetType.CurrentEnemy;
            driver.minTimeSinceSkillSlotLastActivated = 0f;
            driver.noRepeat = true;
            return driver;
        }
    }
}
