using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Marks a Calamity Supernova projectile. comboNumber carries the fired
    /// charge count, Decimation flag, and skin/rage colour flags. This
    /// component scales the blast radius with charges, Decimation, and body
    /// size, picks the colour-matched explosion, and relays the impact sound.
    /// </summary>
    public class TerminusSupernovaProjectile : MonoBehaviour
    {
        ProjectileImpactExplosion explosion;
        CharacterBody ownerBody;
        bool subscribed;

        void Start()
        {
            ProjectileController controller = GetComponent<ProjectileController>();
            explosion = GetComponent<ProjectileImpactExplosion>();
            ownerBody = controller && controller.owner
                ? controller.owner.GetComponent<CharacterBody>() : null;
            if (!explosion)
                return;

            int flags = controller ? controller.Networkcombo : 0;
            bool abominable = Projectiles.ComboHasAbominable(flags);
            bool raging = Projectiles.ComboHasRage(flags);
            bool decimation = Projectiles.ComboHasDecimation(flags);
            int charges = Projectiles.ComboCharges(flags);

            float radius = TerminusTuning.SupernovaBaseRadius +
                charges * TerminusTuning.SupernovaRadiusPerCharge;
            if (decimation)
                radius *= TerminusTuning.SupernovaDecimationRadiusMultiplier;

            if (ownerBody)
            {
                if (ownerBody.skinIndex >= 1)
                    abominable = true;
                radius *= TerminusSeethingRage.RangeScaleFactor(ownerBody);
                TerminusSeethingRage rage = ownerBody.GetComponent<TerminusSeethingRage>();
                if (rage && rage.RageBonus > 0f)
                    raging = true;
            }
            explosion.blastRadius = radius;

            GameObject variant = raging
                ? (abominable ? TerminusEffects.BlastExplosionAbominableRage
                              : TerminusEffects.BlastExplosionDefaultRage)
                : (abominable ? TerminusEffects.BlastExplosionAbominable
                              : TerminusEffects.BlastExplosionDefault);
            if (!variant)
                variant = TerminusEffects.BlastExplosion;
            if (variant)
                explosion.explosionEffect = variant;

            if (!subscribed)
            {
                subscribed = true;
                explosion.OnProjectileExplosion += OnExploded;
            }
            Log.Debug("Abilities", $"Supernova explosion charges={charges} decimation={decimation} " +
                $"radius={radius:0.##} abominable={abominable} rage={raging}");
        }

        void OnDestroy()
        {
            if (explosion && subscribed)
                explosion.OnProjectileExplosion -= OnExploded;
        }

        void OnExploded(BlastAttack attack, BlastAttack.Result result)
        {
            if (!NetworkServer.active || !ownerBody)
                return;
            // The projectile is server-owned, so this is a server-originated
            // sound event. The owner client must play the relayed copy too.
            TerminusSounds.PlayCalamityImpact(ownerBody, transform.position, 1);
            Networking.NetVfxSpawn.Send(ownerBody, 7, 1, transform.position,
                Quaternion.identity, Vector3.one);
        }
    }
}
