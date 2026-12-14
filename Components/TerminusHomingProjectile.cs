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
            int count = Physics.OverlapSphereNonAlloc(transform.position, searchRadius,
                buffer, LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);

            Transform best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                HurtBox hurtBox = buffer[i] ? buffer[i].GetComponentInParent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body)
                    continue;
                if (teamFilter && health.body.teamComponent &&
                    health.body.teamComponent.teamIndex == teamFilter.teamIndex)
                    continue;

                float distance = (health.body.corePosition - transform.position).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = health.body.coreTransform;
                }
            }
            return best;
        }
    }
}
