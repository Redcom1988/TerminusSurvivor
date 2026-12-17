using KinematicCharacterController;
using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Scales the physical player capsule with Terminus size so the body
    /// cannot enter gaps narrower than the model.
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
            float scale = TerminusSeethingRage.RangeScaleFactor(body);
            if (!force && Mathf.Abs(scale - appliedScale) < 0.01f)
                return;
            appliedScale = scale;
            motor.SetCapsuleDimensions(baseRadius * scale, baseHeight * scale, baseYOffset * scale);
        }
    }
}
