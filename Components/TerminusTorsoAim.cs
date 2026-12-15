using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Adds camera pitch to the torso bones during axe swings, where the gesture
    /// layer overrides the animated Aim layer. Runs in LateUpdate, after the
    /// animator has written the pose, and rotates about the body's right axis so
    /// it works whatever the bone orientation is.
    /// </summary>
    public class TerminusTorsoAim : MonoBehaviour
    {
        CharacterBody body;
        InputBankTest inputBank;
        Animator animator;
        Transform spine2;
        Transform neck;
        Transform head;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            inputBank = GetComponent<InputBankTest>();
        }

        void CacheBones()
        {
            animator = TerminusModelAnimator.Get(body);
            spine2 = TerminusModelAnimator.FindBone(body, "spine2");
            neck = TerminusModelAnimator.FindBone(body, "neck");
            head = TerminusModelAnimator.FindBone(body, "head");
        }

        void LateUpdate()
        {
            if (!body || !inputBank)
                return;
            if (!spine2)
            {
                CacheBones();
                if (!spine2)
                    return;
            }
            if (!animator)
                return;

            int layer = animator.GetLayerIndex("Gesture, Override");
            if (layer < 0)
                return;
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(layer);
            if (!info.IsName("Shoot") && !info.IsName("Shoot2"))
                return;

            float pitch = Mathf.Asin(Mathf.Clamp(inputBank.aimDirection.y, -1f, 1f)) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -60f, 60f) * TerminusTuning.TorsoAimMultiplier;
            Vector3 axis = body.gameObject.transform.right;
            Pitch(spine2, pitch * 0.4f, axis);
            Pitch(neck, pitch * 0.3f, axis);
            Pitch(head, pitch * 0.3f, axis);
        }

        static void Pitch(Transform bone, float degrees, Vector3 worldAxis)
        {
            if (!bone || Mathf.Abs(degrees) < 0.01f)
                return;
            // Lean back when looking up.
            bone.rotation = Quaternion.AngleAxis(-degrees, worldAxis) * bone.rotation;
        }
    }
}
