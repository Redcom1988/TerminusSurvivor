using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Server-side version of Paladin's grounding pull. For its duration it
    /// drags an airborne enemy toward the ground. Bosses are pulled down slower.
    /// Grounded enemies are left alone unless they jump or fly during it.
    /// </summary>
    public class TerminusGroundingController : MonoBehaviour
    {
        public float remaining;

        CharacterBody body;
        CharacterMotor motor;
        Rigidbody rb;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            motor = GetComponent<CharacterMotor>();
            rb = GetComponent<Rigidbody>();
        }

        void FixedUpdate()
        {
            if (!NetworkServer.active)
            {
                Destroy(this);
                return;
            }
            remaining -= Time.fixedDeltaTime;
            if (remaining <= 0f)
            {
                Destroy(this);
                return;
            }
            if (!body || !body.healthComponent || !body.healthComponent.alive)
                return;
            if ((body.bodyFlags & CharacterBody.BodyFlags.Unmovable) != 0)
                return;
            float maxFallSpeed = body.isBoss
                ? TerminusTuning.GroundingBossDownSpeed
                : TerminusTuning.GroundingNormalDownSpeed;
            float pull = TerminusTuning.GroundingAcceleration * Time.fixedDeltaTime;

            if (motor)
            {
                Vector3 velocity = motor.velocity;
                if (!motor.isGrounded || velocity.y < -0.1f)
                {
                    velocity.y = Mathf.Max(velocity.y - pull, -maxFallSpeed);
                    motor.velocity = velocity;
                }
            }
            else if (rb && !rb.isKinematic)
            {
                Vector3 velocity = rb.velocity;
                if (velocity.y < -0.1f || velocity.y > 0.1f)
                {
                    velocity.y = Mathf.Max(velocity.y - pull, -maxFallSpeed);
                    rb.velocity = velocity;
                }
            }
        }
    }
}
