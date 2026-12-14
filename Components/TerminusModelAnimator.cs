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
        int comboIndex;
        float lastComboTime;

        /// <summary>Alternates the axe swing clips like a combo.</summary>
        public string NextAxeClip()
        {
            float now = Time.time;
            if (now - lastComboTime > 1.2f)
                comboIndex = 0;
            lastComboTime = now;
            string clip = comboIndex == 0 ? "Shoot" : "Shoot2";
            comboIndex = (comboIndex + 1) % 2;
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
