using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Marks a Decimation Calamity Blast projectile. The prefab carries the
    /// BlastHit and DecimationHit modded damage types on its ProjectileDamage,
    /// and ProjectileImpactExplosion handles terrain and enemy hits. This
    /// component scales the blast radius with Terminus size and relays the
    /// impact sound.
    /// </summary>
    public class TerminusDecimationProjectile : MonoBehaviour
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
            if (explosion)
            {
                // comboNumber carries the skin/rage colour flags from firing.
                int flags = controller ? controller.Networkcombo : 0;
                bool abominable = Projectiles.ComboHasAbominable(flags);
                bool raging = Projectiles.ComboHasRage(flags);
                if (ownerBody && ownerBody.skinIndex >= 1)
                    abominable = true;
                if (ownerBody)
                {
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(ownerBody);
                    explosion.blastRadius = TerminusTuning.DecimationBlastRadius * sizeScale;
                    TerminusSeethingRage rage = ownerBody.GetComponent<TerminusSeethingRage>();
                    if (rage && rage.RageBonus > 0f)
                        raging = true;
                }
                GameObject variant = raging
                    ? (abominable ? TerminusEffects.BlastExplosionAbominableRage
                                  : TerminusEffects.BlastExplosionDefaultRage)
                    : (abominable ? TerminusEffects.BlastExplosionAbominable
                                  : TerminusEffects.BlastExplosionDefault);
                if (!variant)
                    variant = TerminusEffects.BlastExplosion;
                if (variant)
                    explosion.explosionEffect = variant;
            }
            if (explosion && !subscribed)
            {
                subscribed = true;
                explosion.OnProjectileExplosion += OnExploded;
            }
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
