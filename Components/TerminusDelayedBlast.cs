using RoR2;
using TerminusSurvivor.Modules;
using TerminusSurvivor.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Delayed echo hit for Abyssal Empowering. Handles either a second sphere
    /// slam (Seismic Cleave / Crush) or a second fault-line eruption.
    /// </summary>
    public class TerminusDelayedBlast : MonoBehaviour
    {
        CharacterBody body;
        Vector3 start;
        Vector3 end;
        float radius;
        float damage;
        float delay;
        float age;
        bool line;
        bool crush;

        public static void SpawnSphere(CharacterBody body, Vector3 position, float radius,
            float damage, float delay, bool crush)
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusDelayedBlast blast = body.gameObject.AddComponent<TerminusDelayedBlast>();
            blast.body = body;
            blast.start = position;
            blast.end = position;
            blast.radius = radius;
            blast.damage = damage;
            blast.delay = delay;
            blast.line = false;
            blast.crush = crush;
        }

        public static void SpawnLine(CharacterBody body, Vector3 start, Vector3 end,
            float radius, float damage, float delay)
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusDelayedBlast blast = body.gameObject.AddComponent<TerminusDelayedBlast>();
            blast.body = body;
            blast.start = start;
            blast.end = end;
            blast.radius = radius;
            blast.damage = damage;
            blast.delay = delay;
            blast.line = true;
        }

        void FixedUpdate()
        {
            if (!NetworkServer.active || !body)
            {
                Destroy(this);
                return;
            }
            age += Time.fixedDeltaTime;
            if (age < delay)
                return;
            TeamIndex team = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player;
            if (line)
            {
                Vector3 delta = end - start;
                float length = delta.magnitude;
                Vector3 direction = length > 0.01f ? delta / length : body.gameObject.transform.forward;
                Collider[] hits = Physics.OverlapCapsule(start, end, radius,
                    LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
                System.Collections.Generic.HashSet<HealthComponent> seen =
                    new System.Collections.Generic.HashSet<HealthComponent>();
                for (int i = 0; i < hits.Length; i++)
                {
                    HurtBox hurtBox = hits[i] ? hits[i].GetComponent<HurtBox>() : null;
                    HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                    if (!health || !health.body || !health.alive || health == body.healthComponent ||
                        seen.Contains(health))
                        continue;
                    if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                        continue;
                    if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                        continue;
                    seen.Add(health);
                    Fire(health.body.corePosition, 0.2f, 0.5f);
                    health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
                }
                GameObject echoEffect = TerminusEffects.FaultLine;
                int segments = Mathf.Clamp(Mathf.RoundToInt(length / Mathf.Max(1f, radius * 0.8f)) + 1, 3, 12);
                float sizeScale = Mathf.Max(0.6f, radius / 4.5f);
                Quaternion echoRotation = length > 0.01f
                    ? Quaternion.LookRotation(direction) : Quaternion.identity;
                for (int i = 0; i < segments; i++)
                {
                    float t = segments <= 1 ? 0.5f : i / (float)(segments - 1);
                    Vector3 point = Vector3.Lerp(start, end, t);
                    TerminusEffects.Spawn(echoEffect, point, echoRotation, sizeScale);
                }
                TerminusEffects.SpawnShake(end, 0.5f, 0.2f, 40f);
                TerminusAbyssalEnergyMeter.RefundEmpoweredExtraHits(body, seen.Count);
                Log.Debug("Abilities", $"Abyssal delayed line echo start={start} end={end} radius={radius:0.##} hits={seen.Count}");
                Destroy(this);
                return;
            }
            GameObject slamEchoEffect = TerminusEffects.AbyssalSlamFor(body) ??
                TerminusEffects.GolemShockwave;
            TerminusEffects.Spawn(slamEchoEffect, start,
                Quaternion.identity, radius * 1.2f);
            BlastAttack.Result result = Fire(start, radius, 1f);
            TerminusAbyssalEnergyMeter.RefundEmpoweredExtraHits(body, result.hitCount);
            if (crush && body.skillLocator && body.skillLocator.utility)
                NetServerActions.SendSlam(body, start, radius, TerminusTuning.CrushStun,
                    0, 0, true, false, damage);
            Log.Debug("Abilities", $"Abyssal delayed sphere echo position={start} radius={radius:0.##} hits={result.hitCount} crush={crush}");
            Destroy(this);
        }

        BlastAttack.Result Fire(Vector3 position, float blastRadius, float proc)
        {
            return new BlastAttack
            {
                attacker = body.gameObject,
                inflictor = body.gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = blastRadius,
                position = position,
                procCoefficient = proc,
                teamIndex = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic,
                    DamageSource.Utility),
                crit = false
            }.Fire();
        }
    }
}
