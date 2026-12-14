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
        float swingEnd;
        float hitAge;
        bool hasHit;
        bool comboFinisher;

        public override void OnEnter()
        {
            base.OnEnter();
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Primary);
            ApplyOverchargeCost();
            // Fleeting, as in HIFUComms-EscanorPaladinSkills: the swing keeps
            // its fixed duration and attack speed raises damage at 66%
            // effectiveness instead. See THIRD_PARTY_NOTICES.md.
            duration = TerminusTuning.AxeDuration + TerminusTuning.AxeGrace;
            swingEnd = TerminusTuning.AxeSwingFraction * duration;
            hitAge = swingEnd * 0.35f;
            string axeClip = TerminusModelAnimator.NextAxe(characterBody);
            comboFinisher = axeClip == "Shoot2";
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", axeClip, 0.1f);
            TerminusSounds.PlayAxeSwing(characterBody ? characterBody.corePosition : transform.position);
            Transform handBone = TerminusModelAnimator.FindBone(characterBody, "skin03a_blades_base");
            if (handBone)
                TerminusEffects.SpawnAttached(TerminusEffects.AxeSwing, handBone,
                    Vector3.zero, Quaternion.identity);
            else
                TerminusEffects.SpawnAtBody(TerminusEffects.AxeSwing, characterBody);
            TerminusEffects.SpawnShake(characterBody ? characterBody.corePosition : transform.position,
                0.35f, 0.12f, 14f);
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

        public override void OnExit()
        {
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Primary);
            base.OnExit();
        }

        void ApplyOverchargeCost()
        {
            TerminusApoptosis apoptosis = GetComponent<TerminusApoptosis>();
            if (!apoptosis || apoptosis.apoptosis <= 100f || !healthComponent)
                return;
            healthComponent.TakeDamage(new DamageInfo
            {
                attacker = gameObject,
                inflictor = gameObject,
                damage = healthComponent.fullHealth * TerminusTuning.OverchargeSelfDamageFraction,
                position = characterBody ? characterBody.corePosition : transform.position,
                force = Vector3.zero,
                procCoefficient = 0f,
                damageType = new DamageTypeCombo(DamageType.NonLethal, DamageTypeExtended.Generic, DamageSource.Primary)
            });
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

            float seethingScale = TerminusSeethingRage.ScaleFactor(characterBody);
            Collider[] overlaps = Physics.OverlapSphere(origin, TerminusTuning.AxeRadius * seethingScale,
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

                DamageInfo damageInfo = new DamageInfo
                {
                    attacker = gameObject,
                    inflictor = gameObject,
                    damage = damageStat * TerminusTuning.AxeDamageCoefficient,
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
                TerminusEffects.SpawnShake(health.body.corePosition, 0.75f, 0.18f, 24f);

                if (charges && chargeHits < TerminusTuning.AxeChargeHitsPerSwingCap)
                {
                    chargeHits++;
                    charges.AddCharge(TerminusTuning.AxeChargePerHit);
                }
            }

            ApplyFleeting();
            Log.Debug("Abilities", $"Axe hits={swingHits} chargeHits={chargeHits} scale={seethingScale:0.##}");
            TerminusApoptosis.AddFromHit(characterBody, TerminusTuning.SeethingRageHitGain * swingHits);

            if (swingHits > 0)                TerminusSounds.PlayAxeImpact(characterBody ? characterBody.corePosition : transform.position);

            if (swingHits > 0 && NetworkServer.active && healthComponent && characterBody)
            {
                // Swing healing is part of the base kit now, hit-capped.
                int healHits = Mathf.Min(swingHits, TerminusTuning.AxeHealHitsPerSwingCap);
                float healPerHit = comboFinisher
                    ? TerminusTuning.ComboHealPerHit
                    : TerminusTuning.AxeHealPerHit;
                healthComponent.Heal(healthComponent.fullHealth * healPerHit * healHits, default);
            }
        }

        void ApplyFleeting()
        {
            TerminusFleeting.Apply(characterBody, TerminusTuning.FleetingRadius);
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            // Higher than the skill's own priority, so holding the button cannot
            // re-interrupt this state every frame (which spammed the swing sound).
            return InterruptPriority.PrioritySkill;
        }
    }
}
