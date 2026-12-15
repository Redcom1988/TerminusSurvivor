using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// A damped anchor that follows the left hand, so the Siphon VFX does not
    /// whip around with every flick of the mouse.
    /// </summary>
    public class TerminusSiphonAnchor : MonoBehaviour
    {
        public const float Damping = 8f;

        CharacterBody body;
        Transform anchor;
        Transform hand;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            anchor = new GameObject("TerminusSiphonAnchor").transform;
            Transform root = body && body.modelLocator ? body.modelLocator.modelTransform : transform;
            anchor.SetParent(root, false);
            anchor.localPosition = Vector3.zero;
            anchor.localRotation = Quaternion.identity;
        }

        public Transform Anchor
        {
            get { return anchor; }
        }

        void LateUpdate()
        {
            if (!body)
                return;
            if (!hand)
                hand = TerminusModelAnimator.FindBone(body, "l_hand");
            if (!hand || !anchor)
                return;
            float blend = 1f - Mathf.Exp(-Time.deltaTime * Damping);
            anchor.position = Vector3.Lerp(anchor.position, hand.position, blend);
            anchor.rotation = Quaternion.Slerp(anchor.rotation, hand.rotation, blend);
        }
    }
}
