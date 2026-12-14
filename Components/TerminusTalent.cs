using RoR2;
using RoR2.Skills;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Reads the chosen talent from the hidden "Talent" skill slot.
    /// Undying is the default when nothing is selected.
    /// </summary>
    public class TerminusTalent : MonoBehaviour
    {
        public enum Talent
        {
            Undying,
            Crush,
            Decimation,
            SeethingRage
        }

        GenericSkill talentSkill;

        void Awake()
        {
            talentSkill = FindTalentSkill();
        }

        GenericSkill FindTalentSkill()
        {
            GenericSkill[] skills = GetComponents<GenericSkill>();
            for (int i = 0; i < skills.Length; i++)
            {
                if (skills[i] && skills[i].skillName == "Talent")
                    return skills[i];
            }
            return null;
        }

        public Talent Active
        {
            get
            {
                if (!talentSkill)
                    talentSkill = FindTalentSkill();
                string skillName = talentSkill && talentSkill.skillDef ? talentSkill.skillDef.skillName : null;
                if (skillName == "TerminusDecimation")
                    return Talent.Decimation;
                if (skillName == "TerminusSeethingRage")
                    return Talent.SeethingRage;
                if (skillName == "TerminusCrush")
                    return Talent.Crush;
                return Talent.Undying;
            }
        }

        public static Talent GetActive(CharacterBody body)
        {
            TerminusTalent talent = body ? body.GetComponent<TerminusTalent>() : null;
            return talent ? talent.Active : Talent.Undying;
        }

        public static bool Has(CharacterBody body, Talent talent)
        {
            return GetActive(body) == talent;
        }
    }
}
