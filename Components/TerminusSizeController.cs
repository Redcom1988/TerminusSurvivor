using KinematicCharacterController;
using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Scales the fitted physical player capsule with Seething Rage size.
    /// The prefab capsule is already fitted to the default model, so only the
    /// live body scale multiplies it.
    /// </summary>
    public class TerminusSizeController : MonoBehaviour
    {
        CharacterBody body;
        KinematicCharacterMotor motor;
        float baseRadius;
        float baseHeight;
        float baseYOffset;
        float appliedScale = -1f;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            motor = GetComponent<KinematicCharacterMotor>();
        }

        void Start()
        {
            if (!motor)
                motor = GetComponent<KinematicCharacterMotor>();
            if (!motor)
                return;
            baseRadius = motor.CurrentCapsuleRadius;
            baseHeight = motor.CurrentCapsuleHeight;
            baseYOffset = motor.CurrentCapsuleYOffset;
            UpdateCapsule(true);
        }

        void LateUpdate()
        {
            UpdateCapsule(false);
        }

        void UpdateCapsule(bool force)
        {
            if (!body || !motor)
                return;
            float scale = Mathf.Max(0.01f, body.currentScale);
            if (!force && Mathf.Abs(scale - appliedScale) < 0.01f)
                return;
            appliedScale = scale;
            motor.SetCapsuleDimensions(baseRadius * scale, baseHeight * scale, baseYOffset * scale);
        }
    }
}
