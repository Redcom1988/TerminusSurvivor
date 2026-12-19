using EntityStates;
using TerminusSurvivor.Components;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Uses the Terminus animator's full-body Death clip. The vanilla state
    /// tries to play "Death" on the base layer, where Terminus has no such
    /// state, and leaves the upper layers free to override the pose.
    /// </summary>
    public class TerminusDeathState : GenericCharacterDeath
    {
        public override void PlayDeathAnimation(float crossfadeDuration = 0.1f)
        {
            TerminusApoptosis apoptosis = characterBody ? characterBody.GetComponent<TerminusApoptosis>() : null;
            if (apoptosis)
                apoptosis.CancelClientReanimate();
            TerminusModelAnimator.PlayDeath(characterBody);
        }
    }
}
