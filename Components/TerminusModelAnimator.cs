using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Points the skill states at the bundled Terminus model animator,
    /// not the hidden Commando placeholder animator.
    /// </summary>
    public class TerminusModelAnimator : MonoBehaviour
    {
        public Animator animator;

        public static Animator Get(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            return holder ? holder.animator : null;
        }

        public static void Play(CharacterBody body, string layer, string state, float fade)
        {
            Animator target = Get(body);
            if (!target)
                return;
            int index = target.GetLayerIndex(layer);
            if (index < 0)
                return;
            target.CrossFadeInFixedTime(state, fade, index);
        }
    }
}
