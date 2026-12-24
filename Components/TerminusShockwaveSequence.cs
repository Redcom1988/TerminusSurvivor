using R2API;
using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Crush follow-ups: two Stone Golem shockwaves after the slam that damage
    /// and knock back, with no status effect. Runs without locking the player.
    /// </summary>
    public class TerminusShockwaveSequence : MonoBehaviour
    {
        CharacterBody body;
        Vector3 position;
        float slamDamage;
        float slamRadius;
        float age;
        int fired;

        public static void Spawn(CharacterBody body, Vector3 position, float slamDamage, float slamRadius)
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusShockwaveSequence sequence = body.gameObject.AddComponent<TerminusShockwaveSequence>();
            sequence.body = body;
            sequence.position = position;
            sequence.slamDamage = slamDamage;
            sequence.slamRadius = slamRadius > 0f ? slamRadius : TerminusTuning.CrushRadius;
        }

        void FixedUpdate()
        {
            if (!NetworkServer.active || !body)
            {
                Destroy(this);
                return;
            }
            age += Time.fixedDeltaTime;
            if (fired == 0 && age >= 0.8f)
            {
                fired = 1;
                Fire(0.8f, 0.35f);
            }
            else if (fired == 1 && age >= 1.6f)
            {
                fired = 2;
                Fire(0.55f, 0.2f);
                Destroy(this);
            }
        }

        void Fire(float radiusScale, float damageScale)
        {
            float radius = slamRadius * radiusScale;
            // GolemShockwave is LoaderGroundSlam, which uses scale as radius.
            TerminusEffects.Spawn(TerminusEffects.GolemShockwave, position, Quaternion.identity, radius);
            BlastAttack shockwave = new BlastAttack
            {
                attacker = body.gameObject,
                inflictor = body.gameObject,
                baseDamage = slamDamage * damageScale,
                baseForce = 1200f,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.CrushShockwaveProcCoefficient,
                teamIndex = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Utility),
                crit = false
            };
            shockwave.AddModdedDamageType(TerminusDamageTypes.AxeSlamHit);
            shockwave.Fire();
            Log.Debug("Abilities", $"Crush shockwave radiusScale={radiusScale:0.##} damageScale={damageScale:0.##}");
        }
    }
}
