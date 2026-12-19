using RoR2;
using RoR2.Projectile;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Restores a little Siphon meter when a Calamity Blast orb hits an enemy
    /// directly, but only while the funnel is down.
    /// </summary>
    public class TerminusBlastOrb : MonoBehaviour
    {
        ProjectileController controller;
        bool done;
        readonly Collider[] buffer = new Collider[16];

        void Awake()
        {
            controller = GetComponent<ProjectileController>();
        }

        void FixedUpdate()
        {
            if (done || !NetworkServer.active || !controller || !controller.owner)
                return;

            int count = Physics.OverlapSphereNonAlloc(transform.position, 1.2f,
                buffer, LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                HurtBox hurtBox = buffer[i] ? buffer[i].GetComponentInParent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body)
                    continue;

                CharacterBody ownerBody = controller.owner.GetComponent<CharacterBody>();
                if (ownerBody && health.body == ownerBody)
                    continue;

                TeamComponent ownerTeam = controller.owner.GetComponent<TeamComponent>();
                TeamComponent targetTeam = health.body.teamComponent;
                if (ownerTeam && targetTeam && ownerTeam.teamIndex == targetTeam.teamIndex)
                    continue;

                done = true;
                TerminusApoptosis.AddFromHit(ownerBody, TerminusTuning.SeethingRageHitGain);
                // Blast orbs heal a little on hit; Decimation heals more.
                if (ownerBody && ownerBody.healthComponent)
                {
                    float heal = TerminusTalent.Has(ownerBody, TerminusTalent.Talent.Decimation)
                        ? TerminusTuning.DecimationBlastHealFraction
                        : TerminusTuning.BlastHealFraction;
                    ownerBody.healthComponent.Heal(ownerBody.maxHealth * heal, default);
                }
                TerminusSounds.PlayCalamityImpact(ownerBody, transform.position, 1);
                TerminusSiphonMeter siphon = controller.owner.GetComponent<TerminusSiphonMeter>();
                if (siphon && !siphon.active)
                    siphon.AddMeter(TerminusTuning.BlastMeterRefundPoints);
                return;
            }
        }
    }
}
