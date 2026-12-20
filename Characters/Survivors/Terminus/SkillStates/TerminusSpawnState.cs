using EntityStates;
using RoR2;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Podless first spawn. Grants a short invincibility window and returns
    /// to TerminusMainState without the vanilla escape-pod animation.
    /// </summary>
    public class TerminusSpawnState : BaseState
    {
        const float Duration = 0.75f;

        public override void OnEnter()
        {
            base.OnEnter();
            if (NetworkServer.active && characterBody)
                characterBody.AddTimedBuff(RoR2Content.Buffs.HiddenInvincibility, Duration + 1.5f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (fixedAge >= Duration && isAuthority)
                outer.SetNextStateToMain();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Death;
        }
    }
}
