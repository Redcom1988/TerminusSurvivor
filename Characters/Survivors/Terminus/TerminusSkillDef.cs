using RoR2;
using RoR2.Skills;
using TerminusSurvivor.Components;

namespace TerminusSurvivor.Survivors.Terminus
{
    /// <summary>
    /// SkillDef that respects the shared TerminusActionLock, so only one
    /// ability runs at a time (Shatterfall excepted).
    /// </summary>
    public class TerminusSkillDef : SkillDef
    {
        public SkillSlot slot;

        public override bool CanExecute(GenericSkill skillSlot)
        {
            if (!base.CanExecute(skillSlot))
                return false;
            TerminusActionLock actionLock = skillSlot ? skillSlot.GetComponent<TerminusActionLock>() : null;
            return !actionLock || actionLock.CanStart(slot);
        }
    }
}
