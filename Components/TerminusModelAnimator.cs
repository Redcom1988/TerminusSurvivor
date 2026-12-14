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
        const float ComboWindowStart = 20f / 30f; // fire_01 frame 20, end of the swing
        const float ComboWindowEnd = 55f / 30f;   // fire_01 frame 55, back to idle
        string lastAxeClip;
        float lastAxeTime;

        /// <summary>
        /// fire_01 swings until frame 20, holds, and returns to idle after frame 55.
        /// An attack during frames 20-55 continues the combo with fire_02.
        /// Otherwise the combo restarts with fire_01.
        /// </summary>
        public string NextAxeClip()
        {
            float now = Time.time;
            string clip = "Shoot";
            if (lastAxeClip == "Shoot")
            {
                float elapsed = now - lastAxeTime;
                if (elapsed >= ComboWindowStart && elapsed <= ComboWindowEnd)
                    clip = "Shoot2";
            }
            lastAxeClip = clip;
            lastAxeTime = now;
            return clip;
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
