using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Marks a Calamity Supernova projectile. comboNumber carries the fired
    /// charge count and skin/rage colour flags. This component scales the
    /// blast radius with charges and body size, picks the colour-matched
    /// explosion, and relays the impact sound.
    /// </summary>
    public class TerminusSupernovaProjectile : MonoBehaviour
    {
        ProjectileImpactExplosion explosion;
        ProjectileController projectileController;
        CharacterBody ownerBody;
        bool subscribed;
        bool ghostScaled;
        float ghostScaleMultiplier = 1f;

        void Update()
        {
            // Grow the flying plasma orb with spent charges once its ghost
            // exists. Blast radius scaling is handled by the explosion below.
            if (!ghostScaled && projectileController && projectileController.ghost)
            {
                ghostScaled = true;
                if (ghostScaleMultiplier > 1.001f)
                    ((Component)projectileController.ghost).transform.localScale *= ghostScaleMultiplier;
            }
        }

        void Start()
        {
            ProjectileController controller = GetComponent<ProjectileController>();
            projectileController = controller;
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

            // comboNumber holds only 5 charge bits. Recover the true charge
            // count from the damage coefficient so huge charge stacks always
            // scale the blast radius too.
            ProjectileDamage supernovaDamage = GetComponent<ProjectileDamage>();
            if (ownerBody && supernovaDamage && ownerBody.damage > 0.01f)
            {
                float coefficient = supernovaDamage.damage / (ownerBody.damage *
                    TerminusAbyssalEmpowering.RitualDamageMultiplier(ownerBody));
                if (decimation)
                    coefficient /= Mathf.Max(0.01f, TerminusTuning.SupernovaDecimationProjectileScale);
                int estimatedCharges = Mathf.Max(0, Mathf.RoundToInt(
                    (coefficient - TerminusTuning.SupernovaDamageCoefficient) /
                    Mathf.Max(0.01f, TerminusTuning.SupernovaDamagePerCharge)));
                // The 5-bit combo count is exact up to 31 charges. Only trust
                // the damage estimate for larger stacks.
                if (estimatedCharges > Projectiles.ComboChargeMask &&
                    estimatedCharges > charges)
                    charges = estimatedCharges;
            }

            float radius = TerminusTuning.SupernovaBaseRadius +
                charges * TerminusTuning.SupernovaRadiusPerCharge;
            ghostScaleMultiplier = Mathf.Clamp(
                1f + charges * TerminusTuning.SupernovaChargeGhostScalePerCharge, 1f, 4f);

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
            Log.Debug("Abilities", $"Supernova explosion charges={charges} " +
                $"radius={radius:0.##} ghostScale={ghostScaleMultiplier:0.##} abominable={abominable} rage={raging}");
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
            if (TerminusAbyssalEmpowering.IsEmpowered(ownerBody))
            {
                TerminusAbyssalEmpowering.SupernovaRupture(ownerBody, transform.position,
                    attack.baseDamage, explosion ? explosion.blastRadius : TerminusTuning.SupernovaBaseRadius);
            }
        }
    }
}
