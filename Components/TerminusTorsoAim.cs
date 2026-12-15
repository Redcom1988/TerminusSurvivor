using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Procedurally aims the torso during gesture animations (axe swings and
    /// Calamity Blast), where the Gesture layer owns the upper body and the Aim
    /// layer is disabled. Runs in LateUpdate after the Animator has written the
    /// pose, rotating about the body's right axis so it works whatever the bone
    /// orientation is.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class TerminusTorsoAim : MonoBehaviour
    {
        CharacterBody body;
        InputBankTest inputBank;
        Animator animator;
        Transform spine1;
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
            spine1 = TerminusModelAnimator.FindBone(body, "spine1");
            spine2 = TerminusModelAnimator.FindBone(body, "spine2");
            neck = TerminusModelAnimator.FindBone(body, "neck");
            head = TerminusModelAnimator.FindBone(body, "head");
        }

        void LateUpdate()
        {
            if (!body || !inputBank)
                return;
            if (!animator || !spine2)
            {
                CacheBones();
                if (!animator || !spine2)
                    return;
            }
            if (!animator.enabled)
                return;

            int layer = animator.GetLayerIndex("Gesture, Override");
            if (layer < 0)
                return;
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(layer);
            if (!info.IsName("Shoot") && !info.IsName("Shoot2") &&
                !info.IsName("Blast") && !info.IsName("BlastEnter"))
                return;

            Vector3 aim = inputBank.aimDirection;
            if (aim.sqrMagnitude < 0.0001f)
                return;
            float pitch = Mathf.Asin(Mathf.Clamp(aim.y / aim.magnitude, -1f, 1f)) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -60f, 60f) * TerminusTuning.TorsoAimMultiplier;
            Vector3 axis = body.gameObject.transform.right;
            Pitch(spine1, pitch * 0.15f, axis);
            Pitch(spine2, pitch * 0.35f, axis);
            Pitch(neck, pitch * 0.25f, axis);
            Pitch(head, pitch * 0.25f, axis);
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
