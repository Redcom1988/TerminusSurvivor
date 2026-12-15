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
            string axeClip = TerminusModelAnimator.NextAxe(characterBody);
            comboFinisher = axeClip == "Shoot2";
            // The combo finisher is faster, with a shorter grace, but the grace
            // after it is the normal one.
            duration = TerminusTuning.AxeDuration *
                (comboFinisher ? TerminusTuning.ComboFinisherDurationMult : 1f) +
                TerminusTuning.AxeGrace *
                (comboFinisher ? TerminusTuning.ComboFinisherGraceMult : 1f);
            swingEnd = TerminusTuning.AxeSwingFraction * duration;
            hitAge = swingEnd * 0.35f;
            TerminusModelAnimator.Play(characterBody, "Gesture, Override", axeClip, 0.1f);
            // fire_01 has a startup delay; fire_02 does not.
            feedbackDelay = comboFinisher ? 0f : TerminusTuning.AxeFeedbackDelay;
            if (feedbackDelay <= 0f)
                PlaySwingFeedback();
        }

        float feedbackDelay;

        void PlaySwingFeedback()
        {
            TerminusSounds.PlayAxeSwing(characterBody ? characterBody.corePosition : transform.position);
            // Visual only: a red slash while the Rage damage boost is active.
            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            GameObject swingEffect = rage && rage.RageBonus > 0f && TerminusEffects.AxeSwingRage
                ? TerminusEffects.AxeSwingRage
                : TerminusEffects.AxeSwing;
            // Paladin-style: ride the swing bone, alternating per combo step.
            Transform swingBone = TerminusModelAnimator.FindChild(characterBody,
                comboFinisher ? "SwingLeft" : "SwingRight");
            if (swingBone)
            {
                GameObject swingInstance = TerminusEffects.SpawnAttached(TerminusEffects.AxeSwing,
                    swingBone, Vector3.zero, Quaternion.identity);
                if (swingInstance)
                {
                    // Follow the bone for position, but force a horizontal disc:
                    // the hand bone's own orientation is arbitrary.
                    Vector3 forward = characterDirection ? characterDirection.forward : transform.forward;
                    swingInstance.transform.rotation =
                        Quaternion.LookRotation(Vector3.up, forward) *
                        Quaternion.AngleAxis(TerminusTuning.SwingVfxRoll, Vector3.up);
                }
            }
            else
            {
                Vector3 forward = characterDirection ? characterDirection.forward : transform.forward;
                float vfxScale = TerminusSeethingRage.ScaleFactor(characterBody);
                Vector3 mirror = comboFinisher ? Vector3.one : new Vector3(-1f, 1f, 1f);
                Vector3 swingPosition = (characterBody ? characterBody.corePosition : transform.position) +
                    forward * (1.2f * vfxScale) + Vector3.up * (0.6f * vfxScale);
                Quaternion swingRotation = Quaternion.LookRotation(Vector3.up, forward) *
                    Quaternion.AngleAxis(TerminusTuning.SwingVfxRoll, Vector3.up);
                TerminusEffects.SpawnAt(TerminusEffects.AxeSwing, swingPosition,
                    swingRotation, Vector3.Scale(mirror, Vector3.one * vfxScale));
            }
            TerminusEffects.SpawnShake(characterBody ? characterBody.corePosition : transform.position,
                0.6f, 0.15f, 40f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (feedbackDelay > 0f)
            {
                feedbackDelay -= Time.fixedDeltaTime;
                if (feedbackDelay <= 0f)
                    PlaySwingFeedback();
            }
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
            TerminusSeethingRage.ApplyOverchargeCost(characterBody, TerminusTuning.RageCostPrimary);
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
                TerminusEffects.SpawnShake(health.body.corePosition, 1.2f, 0.25f, 60f);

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
