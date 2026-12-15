using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Damped anchor at the Siphon absorb origin, facing the absorb direction.
    /// The hit cone starts at body position + 1.5m * currentScale and points
    /// along the aim direction, so the VFX uses the same origin and facing.
    /// </summary>
    public class TerminusSiphonAnchor : MonoBehaviour
    {
        public const float Damping = 8f;

        CharacterBody body;
        InputBankTest inputBank;
        Transform anchor;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            inputBank = GetComponent<InputBankTest>();
            anchor = new GameObject("TerminusSiphonAnchor").transform;
            Transform root = body && body.modelLocator ? body.modelLocator.modelTransform : transform;
            anchor.SetParent(root, false);
            anchor.localPosition = Vector3.zero;
            anchor.localRotation = Quaternion.identity;
            SnapToAbsorbOrigin();
        }

        public Transform Anchor
        {
            get { return anchor; }
        }

        Vector3 VisualCenter(Vector3 aim)
        {
            float sizeScale = body ? Mathf.Max(1f, body.currentScale) : 1f;
            Vector3 origin = transform.position + Vector3.up * (1.5f * sizeScale);
            Vector3 flatAim = aim;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude < 0.0001f)
                flatAim = transform.forward;
            flatAim.Normalize();
            Vector3 left = Vector3.Cross(flatAim, Vector3.up).normalized;
            return origin +
                flatAim * (TerminusTuning.SiphonVfxForwardOffset * sizeScale) +
                left * (TerminusTuning.SiphonVfxSideOffset * sizeScale) +
                Vector3.up * (TerminusTuning.SiphonVfxVerticalOffset * sizeScale);
        }

        Vector3 AimDirection()
        {
            Vector3 aim = inputBank ? inputBank.aimDirection : transform.forward;
            if (aim.sqrMagnitude < 0.0001f)
                aim = transform.forward;
            return aim.normalized;
        }

        void SnapToAbsorbOrigin()
        {
            if (!body || !anchor)
                return;
            Vector3 aim = AimDirection();
            anchor.position = VisualCenter(aim);
            anchor.rotation = Quaternion.LookRotation(aim);
        }

        void LateUpdate()
        {
            if (!body || !anchor)
                return;
            float blend = 1f - Mathf.Exp(-Time.deltaTime * Damping);
            Vector3 aim = AimDirection();
            anchor.position = Vector3.Lerp(anchor.position, VisualCenter(aim), blend);
            anchor.rotation = Quaternion.Slerp(anchor.rotation,
                Quaternion.LookRotation(aim), blend);
        }
    }
}
