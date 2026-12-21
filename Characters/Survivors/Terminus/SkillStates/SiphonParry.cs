using EntityStates;
using R2API;
using RoR2;
using System.Collections.Generic;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Special: spend all Abyssal Energy to raise the Siphon funnel
    /// for a fixed short parry window. Blocks frontal ranged attacks for
    /// boosted charge gain. When it ends, fire a blast scaled by the energy
    /// spent; a successful block adds bonus damage and radius. Blast damage
    /// builds Calamity Charges, so it feeds the other abilities.
    /// </summary>
    public class SiphonParry : BaseSkillState
    {
        const float IntroDuration = 0.13f;
        const float OutroDuration = 0.17f;
        const float SiphonVfxLifetime = 2.2f;

        TerminusSiphonMeter meter;
        readonly List<GameObject> siphonVfxLayers = new List<GameObject>();
        GameObject siphonLoop;
        bool raised;
        bool idleStarted;
        bool outroStarted;
        bool released;
        bool parried;
        float spentMeter;
        float windowEnd;
        float exitTime;
        float vfxTimer;

        public void NotifyParried()
        {
            parried = true;
        }

        void SpawnSiphonVfx(float scale)
        {
            // Only the owner spawns the layers and relays them. Remote copies
            // receive the relay through NetVfxSpawn, so nothing is duplicated.
            if (!isAuthority)
                return;
            TerminusSiphonAnchor siphonAnchor = GetComponent<TerminusSiphonAnchor>();
            Transform parent = siphonAnchor ? siphonAnchor.Anchor : null;
            if (!parent)
            {
                Transform hand = TerminusModelAnimator.FindBone(characterBody, "l_hand");
                parent = hand;
            }
            if (!parent && characterBody && characterBody.modelLocator)
                parent = characterBody.modelLocator.modelTransform;
            if (!parent)
                return;
            float sizeScale = characterBody ? Mathf.Max(1f, characterBody.currentScale) : 1f;
            float sizeMultiplier = sizeScale /
                TerminusTuning.SiphonVfxReferenceScale *
                TerminusTuning.SiphonVfxScaleMultiplier;
            GameObject instance = TerminusEffects.SpawnAttached(
                TerminusEffects.SiphonEffectFor(characterBody),
                parent, Vector3.zero, Quaternion.identity, scale * sizeMultiplier);
            if (!instance)
                return;
            siphonVfxLayers.Add(instance);
            UnityEngine.Object.Destroy(instance, SiphonVfxLifetime);
            float layeredScale = scale * sizeMultiplier;
            Networking.NetVfxSpawn.Send(characterBody, 2,
                TerminusEffects.VariantIndex(characterBody, false),
                Vector3.zero, Quaternion.identity, Vector3.one * layeredScale);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            meter = GetComponent<TerminusSiphonMeter>();
            // Only the owner and the server decide whether the meter can raise.
            // A remote observer copy must still enter the state for animation.
            if (meter && !meter.CanActivate && (isAuthority || NetworkServer.active))
            {
                outer.SetNextStateToMain();
                return;
            }

            raised = true;
            parried = false;
            TerminusActionLock.TryCancelPrimary(gameObject);
            TerminusModelAnimator.ResetCombo(characterBody);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Special);

            float spent = meter ? Mathf.Max(0f, meter.meter) : 0f;
            spentMeter = spent;
            if (isAuthority && meter)
            {
                if (!NetworkServer.active)
                    meter.SpendMeter(spent);
                Networking.NetServerActions.SendSpendSiphon(characterBody);
            }
            if (meter)
                meter.BeginParryWindow();

            TerminusModelAnimator.SetBool(characterBody, "Siphoning", true);
            TerminusModelAnimator.Play(characterBody, "Special", "QIntro", 0.05f);
            TerminusSounds.PlaySiphonActivate(characterBody,
                characterBody ? characterBody.corePosition : transform.position);
            SpawnSiphonVfx(0.35f);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject);

            // Fixed parry window; spent energy scales the release blast instead.
            float window = TerminusTuning.SiphonParryWindow;
            windowEnd = IntroDuration + window;
            exitTime = windowEnd + OutroDuration + TerminusTuning.SiphonParryRecover;
            Log.Debug("Abilities", $"Siphon Parry window={window:0.##}s spentMeter={spent:0.#}");
        }

        public void RefreshAnimation()
        {
            if (!raised)
                return;
            if (released || outroStarted)
                TerminusModelAnimator.Play(characterBody, "Special", "QOutro", 0.05f);
            else if (idleStarted)
                TerminusModelAnimator.Play(characterBody, "Special", "QIdle", 0.1f);
            else
                TerminusModelAnimator.Play(characterBody, "Special", "QIntro", 0.05f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            // Observers play the same intro, window loop, and outro.
            if (!idleStarted && fixedAge >= IntroDuration)
            {
                idleStarted = true;
                TerminusModelAnimator.Play(characterBody, "Special", "QIdle", 0.1f);
            }
            if (!outroStarted && fixedAge >= windowEnd)
            {
                outroStarted = true;
                TerminusModelAnimator.Play(characterBody, "Special", "QOutro", 0.05f);
                TerminusSounds.StopSiphonLoop(siphonLoop);
                siphonLoop = null;
            }
            if (siphonLoop && characterBody)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (!isAuthority)
                return;

            vfxTimer -= Time.fixedDeltaTime;
            if (vfxTimer <= 0f && !released && meter && meter.active)
            {
                vfxTimer = 0.25f;
                SpawnSiphonVfx(0.3f);
            }

            if (!released && fixedAge >= windowEnd)
            {
                released = true;
                Release();
            }
            if (fixedAge >= exitTime)
                outer.SetNextStateToMain();
        }

        void Release()
        {
            if (meter)
                meter.EndParryWindow();

            float extraMeter = Mathf.Max(0f,
                spentMeter - TerminusTuning.SiphonMinToRaisePoints);
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float coefficient = TerminusTuning.SiphonParryBaseDamageCoefficient +
                extraMeter * TerminusTuning.SiphonParryDamagePerMeter;
            float radius = (TerminusTuning.SiphonParryBaseRadius +
                extraMeter * TerminusTuning.SiphonParryRadiusPerMeter) * sizeScale;
            if (parried)
            {
                coefficient *= TerminusTuning.SiphonParryParryDamageMultiplier;
                radius *= TerminusTuning.SiphonParryParryRadiusMultiplier;
            }

            Vector3 flatForward = inputBank ? inputBank.aimDirection : transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.0001f)
                flatForward = transform.forward;
            flatForward.y = 0f;
            flatForward.Normalize();

            Vector3 bodyCenter = characterBody
                ? characterBody.corePosition
                : transform.position + Vector3.up * (1.5f * sizeScale);
            Vector3 center = bodyCenter + flatForward *
                (TerminusTuning.SiphonParryForwardOffset * sizeScale);
            TeamIndex team = characterBody && characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;

            BlastAttack blast = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damageStat * coefficient,
                baseForce = 0f,
                radius = radius,
                position = center,
                procCoefficient = TerminusTuning.SiphonParryProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                crit = RollCrit(),
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Secondary),
                attackerFiltering = AttackerFiltering.NeverHitSelf
            };
            if (parried)
            {
                blast.AddModdedDamageType(TerminusDamageTypes.SiphonParryHit);
            }
            blast.Fire();

            TerminusSeethingRage rage = GetComponent<TerminusSeethingRage>();
            bool raging = rage && rage.RageBonus > 0f;
            GameObject explosion = TerminusEffects.BlastExplosionFor(characterBody, raging);
            float explosionScale = Mathf.Max(1f,
                radius / (TerminusTuning.SiphonParryBaseRadius *
                          TerminusSeethingRage.BaseSizeMultiplier));
            TerminusEffects.Spawn(explosion, center, Quaternion.identity, explosionScale);
            // A second, smaller blast in front makes the long forward reach
            // of the release readable instead of one compact sphere at the body.
            Vector3 forwardTip = center + flatForward * (radius * 0.5f);
            TerminusEffects.Spawn(explosion, forwardTip, Quaternion.identity, explosionScale * 0.65f);
            TerminusEffects.SpawnShake(center, TerminusTuning.BlastShakeAmplitude * 2f, 0.2f,
                Mathf.Max(30f, radius * 2f));
            int shotIndex = TerminusModelAnimator.NextConsecutiveShot(characterBody);
            TerminusSounds.PlayCalamityFire(characterBody, bodyCenter, shotIndex);
            TerminusSounds.PlayCalamityImpact(characterBody, center, 1);
            Networking.NetVfxSpawn.Send(characterBody, 7, 1, center,
                Quaternion.identity, Vector3.one);
            Log.Debug("Abilities", $"Siphon Parry release spentMeter={spentMeter:0.#} parried={parried} " +
                $"coefficient={coefficient:0.##} radius={radius:0.##} center={center} " +
                $"server={NetworkServer.active} authority={isAuthority}");
        }

        public override void OnExit()
        {
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Special);
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
            for (int i = 0; i < siphonVfxLayers.Count; i++)
            {
                if (siphonVfxLayers[i])
                    Destroy(siphonVfxLayers[i]);
            }
            siphonVfxLayers.Clear();
            if (meter)
                meter.EndParryWindow();
            if (raised)
            {
                TerminusModelAnimator.SetBool(characterBody, "Siphoning", false);
                if (!outroStarted)
                    TerminusModelAnimator.Play(characterBody, "Special", "QOutro", 0.05f);
                TerminusSounds.PlaySiphonEnd(characterBody,
                    characterBody ? characterBody.corePosition : transform.position);
            }
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }
    }
}
