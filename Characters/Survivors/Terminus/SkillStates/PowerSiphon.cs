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
    /// Special: raises the Siphon funnel while the button is held.
    /// The meter itself lives on TerminusAbyssalEnergyMeter.
    /// </summary>
    public class PowerSiphon : BaseSkillState
    {
        TerminusAbyssalEnergyMeter meter;
        bool raised;
        GameObject siphonLoop;
        TerminusSiphonDebugOverlay debugOverlay;
        const float SiphonVfxLifetime = 2.2f;
        readonly List<GameObject> siphonVfxLayers = new List<GameObject>();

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
            // Match the absorb radius scale: absorb uses max(1, body.currentScale).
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

        void PushNearbyEnemies()
        {
            if (!NetworkServer.active || !characterBody)
                return;
            float sizeScale = Mathf.Max(1f, characterBody.currentScale);
            float radius = TerminusTuning.SiphonActivationPushRadius * sizeScale;
            Vector3 origin = transform.position + Vector3.up * (1f * sizeScale);
            Collider[] overlaps = Physics.OverlapSphere(origin, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<HealthComponent> pushed = new HashSet<HealthComponent>();
            TeamIndex team = characterBody.teamComponent ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            int count = 0;
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == characterBody.healthComponent ||
                    pushed.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                pushed.Add(health);
                CharacterMotor motor = health.body.characterMotor;
                if (!motor)
                    continue;
                Vector3 away = health.body.corePosition - transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.0001f)
                    away = -transform.forward;
                away.Normalize();
                motor.ApplyForce((away + Vector3.up * 0.25f) *
                    (TerminusTuning.SiphonActivationPushForce * sizeScale), true, false);
                count++;
            }
            if (count > 0)
                Log.Debug("Abilities", $"Siphon activation push={count} radius={radius:0.##}");
        }

        public override void OnEnter()
        {
            base.OnEnter();
            meter = GetComponent<TerminusAbyssalEnergyMeter>();
            // Only the owner and the server decide whether the meter can raise.
            // A remote observer copy must still enter the state for animation.
            if (meter && !meter.CanActivate && (isAuthority || NetworkServer.active))
            {
                outer.SetNextStateToMain();
                return;
            }

            raised = true;
            TerminusActionLock.TryCancelPrimary(gameObject);
            TerminusModelAnimator.ResetCombo(characterBody);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Special);
            if (meter)
                meter.SetActive(true);
            PushNearbyEnemies();
            GenericSkill specialSkill = characterBody && characterBody.skillLocator ? characterBody.skillLocator.special : null;
            Log.Debug("Abilities", $"Siphon raised, meter={meter.meter:0.#} max={meter.MaxMeter:0.#} recharge={meter.RechargeMultiplier:0.##}x " +
                $"specialStock={(specialSkill ? specialSkill.stock : 0)}/{ (specialSkill ? specialSkill.maxStock : 0)} " +
                $"bonusStock={(specialSkill ? specialSkill.bonusStockFromBody : 0)} " +
                $"baseMaxStock={(specialSkill && specialSkill.skillDef ? specialSkill.skillDef.baseMaxStock : 0)}");
            TerminusModelAnimator.SetBool(characterBody, "Siphoning", true);
            TerminusModelAnimator.Play(characterBody, "Special", "QIntro", 0.05f);
            TerminusSounds.PlaySiphonActivate(characterBody, characterBody ? characterBody.corePosition : transform.position);
            SpawnSiphonVfx(0.35f);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject);
            if (isAuthority && TerminusConfig.SiphonDebugOverlay != null && TerminusConfig.SiphonDebugOverlay.Value)
            {
                debugOverlay = TerminusSiphonDebugOverlay.Create(characterBody);
                float sizeScale = characterBody ? Mathf.Max(1f, characterBody.currentScale) : 1f;
                Vector3 center = transform.position + Vector3.up * (1.5f * sizeScale);
                Log.Debug("Abilities", $"Siphon debug: center={center} radius={TerminusTuning.SiphonAbsorbRadius * sizeScale:0.##} halfAngle={TerminusTuning.SiphonConeHalfAngle:0.##} sizeScale={sizeScale:0.##}");
            }
        }

        bool idleStarted;
        const float IntroDuration = 0.13f;

        public void RefreshAnimation()
        {
            if (!raised)
                return;
            if (idleStarted)
                TerminusModelAnimator.Play(characterBody, "Special", "QIdle", 0.1f);
            else
                TerminusModelAnimator.Play(characterBody, "Special", "QIntro", 0.05f);
        }
        float vfxTimer;

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            // Observers play the idle loop too; QIntro has no exit transition.
            if (!idleStarted && fixedAge >= IntroDuration)
            {
                idleStarted = true;
                TerminusModelAnimator.Play(characterBody, "Special", "QIdle", 0.1f);
            }
            if (siphonLoop && characterBody)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (!isAuthority)
                return;

            // Keep a visible funnel up only while the Siphon is actually active.
            vfxTimer -= Time.fixedDeltaTime;
            if (vfxTimer <= 0f && meter && meter.active)
            {
                vfxTimer = 0.25f;
                SpawnSiphonVfx(0.3f);
            }

            bool held = inputBank && inputBank.skill4.down;
            if (characterBody && characterBody.isSprinting)
                held = false;
            // Cannot drop the funnel during the first half second.
            if (fixedAge < MinHoldDuration)
                held = true;
            if (!meter || !meter.active || !held)
                outer.SetNextStateToMain();
        }

        const float MinHoldDuration = 0.5f;

        public override void OnExit()
        {
            base.OnExit();
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Special);
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
            if (debugOverlay)
                Destroy(debugOverlay.gameObject);
            debugOverlay = null;
            for (int i = 0; i < siphonVfxLayers.Count; i++)
            {
                if (siphonVfxLayers[i])
                    Destroy(siphonVfxLayers[i]);
            }
            siphonVfxLayers.Clear();
            if (raised)
            {
                if (meter)
                    meter.SetActive(false);
                TerminusModelAnimator.SetBool(characterBody, "Siphoning", false);
                TerminusModelAnimator.Play(characterBody, "Special", "QOutro", 0.05f);
                TerminusSounds.PlaySiphonEnd(characterBody, characterBody ? characterBody.corePosition : transform.position);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }
    }
}
