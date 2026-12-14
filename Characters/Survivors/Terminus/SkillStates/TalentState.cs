using EntityStates;
using RoR2;

namespace TerminusSurvivor.SkillStates
{
    public class TalentState : BaseSkillState
    {
        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (fixedAge >= 0.05f && isAuthority)
                outer.SetNextStateToMain();
        }
    }
}
