using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Slight homing for Decimation orbs.
    /// </summary>
    public class TerminusHomingProjectile : MonoBehaviour
    {
        public float turnRate = 220f;
        public float searchRadius = 20f;
        public float homingDuration = 2f;

        Rigidbody body;
        TeamFilter teamFilter;
        float age;
        readonly Collider[] buffer = new Collider[32];

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            teamFilter = GetComponent<TeamFilter>();
        }

        void FixedUpdate()
        {
            if (!NetworkServer.active || !body)
                return;

            age += Time.fixedDeltaTime;
            if (age > homingDuration)
                return;

            Transform target = FindTarget();
            if (!target)
                return;

            float speed = body.velocity.magnitude;
            if (speed < 0.01f)
                return;

            Vector3 desired = (target.position - transform.position).normalized * speed;
            body.velocity = Vector3.RotateTowards(body.velocity, desired,
                turnRate * Mathf.Deg2Rad * Time.fixedDeltaTime, 0f);
        }

        Transform FindTarget()
        {
            Vector3 velocity = body.velocity;
            if (velocity.sqrMagnitude < 0.0001f)
                return null;
            Vector3 forward = velocity.normalized;
            int count = Physics.OverlapSphereNonAlloc(transform.position, searchRadius,
                buffer, LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);

            Transform best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                HurtBox hurtBox = buffer[i] ? buffer[i].GetComponentInParent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive)
                    continue;
                if (teamFilter && health.body.teamComponent &&
                    health.body.teamComponent.teamIndex == teamFilter.teamIndex)
                    continue;
                Vector3 toTarget = health.body.corePosition - transform.position;
                float distance = toTarget.sqrMagnitude;
                if (distance < 0.01f)
                    continue;
                // Only home on enemies in front, so shots never curve backward
                // or upward toward off-axis targets.
                if (Vector3.Dot(toTarget.normalized, forward) < 0.25f)
                    continue;
                if (distance < bestScore)
                {
                    bestScore = distance;
                    best = health.body.coreTransform;
                }
            }
            return best;
        }
    }
}
