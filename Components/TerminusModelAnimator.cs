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

        /// <summary>
        /// The spliced fire_01 hold state decides the combo: an attack while the
        /// wait loop plays continues with fire_02, otherwise fire_01 restarts.
        /// </summary>
        public string NextAxeClip()
        {
            bool inWait = false;
            if (animator)
            {
                int layer = animator.GetLayerIndex("Gesture, Override");
                if (layer >= 0)
                {
                    AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(layer);
                    inWait = info.IsName("WaitLoop");
                    string stateName = inWait ? "WaitLoop"
                        : info.IsName("Shoot") ? "Shoot"
                        : info.IsName("Return") ? "Return"
                        : info.IsName("Shoot2") ? "Shoot2"
                        : info.IsName("Empty") ? "Empty" : "other";
                    Log.Debug("Anim", $"Combo check: state={stateName} normalizedTime={info.normalizedTime:0.##} inWait={inWait}");
                }
            }
            return inWait ? "Shoot2" : "Shoot";
        }

        public static string NextAxe(CharacterBody body)
        {
            TerminusModelAnimator holder = body ? body.GetComponent<TerminusModelAnimator>() : null;
            return holder ? holder.NextAxeClip() : "Shoot";
        }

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
            Log.Debug("Anim", layer + "/" + state + " fade=" + fade);
            target.CrossFadeInFixedTime(state, fade, index);
        }

        public static void SetBool(CharacterBody body, string parameter, bool value)
        {
            Animator target = Get(body);
            if (target)
                target.SetBool(parameter, value);
        }
    }
}
