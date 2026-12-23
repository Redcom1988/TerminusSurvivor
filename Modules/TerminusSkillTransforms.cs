using RoR2;
using RoR2.Skills;
using System.Collections.Generic;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Displays transformed skill names, descriptions, and keywords while
    /// Abyssal Empowering is active. Each transformed SkillDef shares the
    /// original activation state and recharge values.
    /// </summary>
    internal static class TerminusSkillTransforms
    {
        static readonly object Source = new object();
        static readonly Dictionary<SkillDef, SkillDef> EmpoweredByBase =
            new Dictionary<SkillDef, SkillDef>();
        static readonly Dictionary<SkillDef, SkillDef> BaseByEmpowered =
            new Dictionary<SkillDef, SkillDef>();

        internal static void Register(SkillDef baseDef, SkillDef empoweredDef)
        {
            if (!baseDef || !empoweredDef)
                return;
            EmpoweredByBase[baseDef] = empoweredDef;
            BaseByEmpowered[empoweredDef] = baseDef;
        }

        internal static SkillDef Create(SkillDef source, string name, string nameToken,
            string descriptionToken, params string[] keywordTokens)
        {
            if (!source)
                return null;
            SkillDef clone = Object.Instantiate(source);
            (clone as ScriptableObject).name = name;
            clone.skillName = name;
            clone.skillNameToken = nameToken;
            clone.skillDescriptionToken = descriptionToken;
            clone.keywordTokens = keywordTokens;
            // Swapping display must not refill or reset the slot.
            clone.fullRestockOnAssign = false;
            return clone;
        }

        internal static void SetEmpowered(CharacterBody body, bool empowered)
        {
            SkillLocator locator = body ? body.skillLocator : null;
            if (!locator)
                return;
            GenericSkill[] slots =
            {
                locator.primary, locator.secondary, locator.utility, locator.special
            };
            for (int i = 0; i < slots.Length; i++)
            {
                GenericSkill slot = slots[i];
                if (!slot)
                    continue;
                if (empowered)
                {
                    if (slot.HasSkillOverrideOfPriority(GenericSkill.SkillOverridePriority.Upgrade))
                        continue;
                    SkillDef baseDef = slot.baseSkill;
                    if (!baseDef || !EmpoweredByBase.TryGetValue(baseDef, out SkillDef transformed))
                        continue;
                    int stock = slot.stock;
                    float recharge = slot.rechargeStopwatch;
                    slot.SetSkillOverride(Source, transformed, GenericSkill.SkillOverridePriority.Upgrade);
                    slot.stock = stock;
                    slot.rechargeStopwatch = recharge;
                    Log.Debug("Abilities", $"Skill transform {baseDef.skillName} -> {transformed.skillName}");
                }
                else
                {
                    SkillDef current = slot.skillDef;
                    if (!current || !BaseByEmpowered.ContainsKey(current) ||
                        !slot.HasSkillOverrideOfPriority(GenericSkill.SkillOverridePriority.Upgrade))
                        continue;
                    int stock = slot.stock;
                    float recharge = slot.rechargeStopwatch;
                    slot.UnsetSkillOverride(Source, current, GenericSkill.SkillOverridePriority.Upgrade);
                    slot.stock = stock;
                    slot.rechargeStopwatch = recharge;
                    Log.Debug("Abilities", $"Skill transform restored {slot.skillDef.skillName}");
                }
            }
        }
    }
}
