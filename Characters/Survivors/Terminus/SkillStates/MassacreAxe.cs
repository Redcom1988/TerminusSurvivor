using EntityStates;
using RoR2;
using System.Collections.Generic;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// M1: a wide 180 degree axe swing. Steps in toward the target, grants
    /// barrier on hit, feeds Calamity Charges, and forces flyers down.
    /// </summary>
    public class MassacreAxe : BaseSkillState
    {
        float duration;
        float hitAge;
        bool hasHit;

        public override void OnEnter()
        {
            base.OnEnter();
            // Fleeting, as in HIFUComms-EscanorPaladinSkills: the swing keeps
            // its fixed duration and attack speed raises damage at 66%
            // effectiveness instead. See THIRD_PARTY_NOTICES.md.
            duration = TerminusTuning.AxeDuration;
            hitAge = duration * 0.35f;
            TerminusModelAnimator.Play(characterBody, "Gesture, Override",
                TerminusModelAnimator.NextAxe(characterBody), 0.1f);
            TerminusSounds.PlayAxeSwing(characterBody ? characterBody.corePosition : transform.position);
            TerminusEffects.SpawnAtBody(TerminusEffects.AxeSwing, characterBody);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!isAuthority)
                return;
            if (!hasHit && fixedAge >= hitAge)
            {
                hasHit = true;
                DoHit();
            }
            if (fixedAge >= duration)
                outer.SetNextStateToMain();
        }

        void DoHit()
        {
            if (!characterBody)
                return;

            Vector3 origin = transform.position + Vector3.up * 1f;
            Vector3 forward = inputBank ? inputBank.aimDirection : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();

            // Short step toward the target so kiting enemies stay in range.
            if (characterMotor)
                characterMotor.velocity += forward * 3f;

            TerminusCalamityCharge charges = GetComponent<TerminusCalamityCharge>();
            TerminusTalent.Talent talent = TerminusTalent.GetActive(characterBody);

            Collider[] overlaps = Physics.OverlapSphere(origin, TerminusTuning.AxeRadius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<HealthComponent> damaged = new HashSet<HealthComponent>();
            int swingHits = 0;
            int chargeHits = 0;

            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || health == healthComponent)
                    continue;
                if (damaged.Contains(health))
                    continue;

                Vector3 to = health.body.corePosition - origin;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f && Vector3.Dot(to.normalized, forward) < 0f)
                    continue;

                if (!FriendlyFireManager.ShouldSplashHitProceed(health, GetTeam()))
                    continue;

                damaged.Add(health);
                swingHits++;

                // Fleeting: attack speed adds damage at 66% effectiveness.
                float attackSpeedBonus = Mathf.Max(0f, attackSpeedStat - 1f) * 0.66f;
                DamageInfo damageInfo = new DamageInfo
                {
                    attacker = gameObject,
                    inflictor = gameObject,
                    damage = damageStat * TerminusTuning.AxeDamageCoefficient * (1f + attackSpeedBonus),
                    position = health.body.corePosition,
                    force = Vector3.up * 20f,
                    crit = RollCrit(),
                    damageColorIndex = DamageColorIndex.Default,
                    procCoefficient = TerminusTuning.AxeProcCoefficient,
                    damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Primary)
                };
                health.TakeDamage(damageInfo);
                GlobalEventManager.instance.OnHitEnemy(damageInfo, health.gameObject);
                GlobalEventManager.instance.OnHitAll(damageInfo, health.gameObject);
                TerminusEffects.Spawn(TerminusEffects.AxeImpact, health.body.corePosition,
                    Quaternion.LookRotation((health.body.corePosition - origin).normalized, Vector3.up));

                if (charges && chargeHits < TerminusTuning.AxeChargeHitsPerSwingCap)
                {
                    chargeHits++;
                    charges.AddCharge(TerminusTuning.AxeChargePerHit);
                }
            }

            ApplyFleeting();

            if (swingHits > 0)
                TerminusSounds.PlayAxeImpact(characterBody ? characterBody.corePosition : transform.position);

            if (swingHits > 0 && NetworkServer.active && healthComponent && characterBody)
            {
                healthComponent.AddBarrier(characterBody.maxHealth * TerminusTuning.AxeBarrierFraction);

                if (talent == TerminusTalent.Talent.Undying &&
                    healthComponent.health < healthComponent.fullHealth * TerminusTuning.UndyingHealthThreshold)
                {
                    int healHits = Mathf.Min(swingHits, TerminusTuning.UndyingHealHitsPerSwingCap);
                    healthComponent.Heal(healthComponent.fullHealth *
                        TerminusTuning.UndyingHealPerHit * healHits, default);
                }
            }
        }

        void ApplyFleeting()
        {
            if (!NetworkServer.active)
                return;

            Collider[] overlaps = Physics.OverlapSphere(transform.position, TerminusTuning.FleetingRadius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<CharacterBody> bodies = new HashSet<CharacterBody>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                CharacterBody body = hurtBox && hurtBox.healthComponent ? hurtBox.healthComponent.body : null;
                if (!body || body == characterBody || bodies.Contains(body))
                    continue;
                bodies.Add(body);

                CharacterMotor motor = body.characterMotor;
                if (!motor || motor.isGrounded)
                    continue;

                float force = body.isBoss ? 800f : 1600f;
                motor.ApplyForce(Vector3.down * force, true, false);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return hasHit ? InterruptPriority.Skill : InterruptPriority.PrioritySkill;
        }
    }
}
