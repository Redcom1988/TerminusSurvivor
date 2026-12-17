using RoR2;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Fleeting: forces flying enemies toward the ground. Bosses only dip partway.
    /// </summary>
    internal static class TerminusFleeting
    {
        internal static void Apply(CharacterBody source, float radius, float normalForce = 1600f,
            float bossForce = 800f)
        {
            if (!NetworkServer.active || !source)
                return;

            Collider[] overlaps = Physics.OverlapSphere(source.gameObject.transform.position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<CharacterBody> bodies = new HashSet<CharacterBody>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                CharacterBody body = hurtBox && hurtBox.healthComponent ? hurtBox.healthComponent.body : null;
                if (!body || body == source || bodies.Contains(body))
                    continue;
                if (body.teamComponent && source.teamComponent &&
                    body.teamComponent.teamIndex == source.teamComponent.teamIndex)
                    continue;
                if (body.healthComponent && !body.healthComponent.alive)
                    continue;
                bodies.Add(body);

                CharacterMotor motor = body.characterMotor;
                if (!motor || motor.isGrounded)
                    continue;

                float force = body.isBoss ? bossForce : normalForce;
                motor.ApplyForce(Vector3.down * force, true, false);
                // Also drive the velocity down directly so high flyers reach
                // the ground instead of hovering against the impulse.
                float downwardSpeed = body.isBoss ? 22f : 45f;
                Vector3 velocity = motor.velocity;
                velocity.y = Mathf.Min(velocity.y, -downwardSpeed);
                motor.velocity = velocity;
            }
        }
    }
}
