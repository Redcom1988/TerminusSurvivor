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
    /// Alternate Utility: turn into a rock boulder and roll forward. Contact
    /// damage scales with current roll speed. Crush turns the end of the roll
    /// into a 12m Crush slam that pulls, stuns, and sends two shockwaves.
    /// </summary>
    public class BoulderRoll : BaseSkillState
    {
        bool ended;
        float recoveryTimer;
        Vector3 rollDirection;
        float currentSpeed;
        GameObject boulderVisual;
        Material boulderMaterial;
        readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        readonly List<bool> hiddenRendererStates = new List<bool>();
        readonly HashSet<HealthComponent> hitThisRoll = new HashSet<HealthComponent>();

        public bool IsRolling
        {
            get { return !ended; }
        }

        float SizeScale
        {
            get { return characterBody ? Mathf.Max(1f, characterBody.currentScale) : 1f; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Utility);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            rollDirection = inputBank ? inputBank.aimDirection : transform.forward;
            rollDirection.y = 0f;
            if (rollDirection.sqrMagnitude < 0.0001f)
                rollDirection = transform.forward;
            rollDirection.y = 0f;
            rollDirection.Normalize();
            currentSpeed = TerminusTuning.BoulderStartSpeed;
            BuildVisual();
            TerminusSounds.PlayShatterfallLeap(characterBody,
                characterBody ? characterBody.corePosition : transform.position);
            Log.Debug("Abilities", $"Boulder Roll start speed={currentSpeed:0.##} dir={rollDirection}");
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (ended)
            {
                recoveryTimer -= Time.fixedDeltaTime;
                if (recoveryTimer <= 0f)
                    outer.SetNextStateToMain();
                return;
            }
            if (!isAuthority)
                return;
            if (!characterMotor || !characterBody)
            {
                EndRoll();
                return;
            }
            if (fixedAge >= TerminusTuning.BoulderMaxDuration ||
                (fixedAge >= TerminusTuning.BoulderMinDuration && inputBank &&
                 !inputBank.skill3.down))
            {
                EndRoll();
                return;
            }

            float dt = Time.fixedDeltaTime;
            Vector3 desired = inputBank ? inputBank.moveVector : Vector3.zero;
            desired.y = 0f;
            if (desired.sqrMagnitude > 0.01f)
            {
                desired.Normalize();
                rollDirection = Vector3.RotateTowards(rollDirection, desired,
                    TerminusTuning.BoulderTurnRate * Mathf.Deg2Rad * dt, 0f);
                rollDirection.y = 0f;
                rollDirection.Normalize();
            }

            currentSpeed = Mathf.Min(TerminusTuning.BoulderMaxSpeed,
                currentSpeed + TerminusTuning.BoulderAcceleration * dt);
            float scale = SizeScale;
            Vector3 core = characterBody.corePosition;
            RaycastHit wall;
            if (Physics.SphereCast(core, 0.4f * scale, rollDirection, out wall,
                currentSpeed * dt + 0.25f * scale, LayerIndex.world.mask,
                QueryTriggerInteraction.Ignore))
            {
                EndRoll();
                return;
            }

            Vector3 velocity = rollDirection * currentSpeed;
            velocity.y = characterMotor.velocity.y;
            characterMotor.velocity = velocity;

            HitEnemies(scale);
            if (fixedAge >= TerminusTuning.BoulderMaxDuration)
                EndRoll();
        }

        void HitEnemies(float scale)
        {
            float radius = TerminusTuning.BoulderHitRadius * scale;
            Vector3 center = characterBody.corePosition;
            Collider[] overlaps = Physics.OverlapSphere(center, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == characterBody.healthComponent ||
                    hitThisRoll.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                hitThisRoll.Add(health);
                float coefficient = TerminusTuning.BoulderDamageCoefficient +
                    currentSpeed * TerminusTuning.BoulderDamagePerSpeed;
                float damage = damageStat * coefficient;
                BlastAttack hit = new BlastAttack
                {
                    attacker = gameObject,
                    inflictor = gameObject,
                    baseDamage = damage,
                    baseForce = TerminusTuning.BoulderKnockbackForce,
                    radius = 0.2f,
                    position = health.body.corePosition,
                    procCoefficient = TerminusTuning.BoulderProcCoefficient,
                    teamIndex = team,
                    falloffModel = BlastAttack.FalloffModel.None,
                    damageType = new DamageTypeCombo(DamageType.Generic,
                        DamageTypeExtended.Generic, DamageSource.Utility),
                    crit = RollCrit(),
                    attackerFiltering = AttackerFiltering.NeverHitSelf
                };
                hit.AddModdedDamageType(TerminusDamageTypes.BoulderHit);
                hit.Fire();
                TerminusEffects.Spawn(TerminusEffects.ShatterfallImpact,
                    health.body.corePosition, Quaternion.identity, 2.5f * scale);
                TerminusEffects.SpawnShake(health.body.corePosition, 0.6f, 0.12f, 35f);
                TerminusSounds.PlayShatterfallImpact(characterBody, health.body.corePosition, 40f);
                Log.Debug("Abilities", $"Boulder hit enemy={health.body.name} speed={currentSpeed:0.##} " +
                    $"damage={damage:0.#}");
            }
        }

        void EndRoll()
        {
            if (ended)
                return;
            ended = true;
            recoveryTimer = TerminusTuning.BoulderRecovery;
            if (characterMotor)
            {
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }
            FinishVisual();
            if (isAuthority && TerminusTalent.Has(characterBody, TerminusTalent.Talent.Crush))
                DoCrushSlam();
            Log.Debug("Abilities", $"Boulder Roll end age={fixedAge:0.##} speed={currentSpeed:0.##}");
        }

        void DoCrushSlam()
        {
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float radius = TerminusTuning.CrushRadius * sizeScale;
            float coefficient = (TerminusTuning.BoulderDamageCoefficient +
                currentSpeed * TerminusTuning.BoulderDamagePerSpeed) *
                TerminusTuning.BoulderCrushSlamMultiplier;
            float damage = damageStat * coefficient;
            Vector3 position = transform.position;
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack crushHit = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.UndyingOathCrushProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Utility),
                crit = RollCrit(),
                attackerFiltering = AttackerFiltering.NeverHitSelf
            };
            crushHit.AddModdedDamageType(TerminusDamageTypes.BoulderHit);
            crushHit.Fire();
            TerminusEffects.Spawn(TerminusEffects.CrushSlam, position,
                Quaternion.identity, sizeScale);
            TerminusEffects.Spawn(TerminusEffects.ShatterfallImpact, position,
                Quaternion.identity, radius);
            TerminusEffects.SpawnShake(position, 1.2f, 0.25f, 60f);
            TerminusSounds.PlayShatterfallImpact(characterBody, position, 100f);
            Networking.NetServerActions.SendSlam(characterBody, position, radius,
                TerminusTuning.CrushStun, 0, 0, true, false, damage);
            Log.Debug("Abilities", $"Boulder Crush slam radius={radius:0.##} damage={damage:0.#}");
        }

        void BuildVisual()
        {
            Transform model = characterBody && characterBody.modelLocator
                ? characterBody.modelLocator.modelTransform : null;
            Renderer source = null;
            if (model)
            {
                Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer renderer = renderers[i];
                    if (!renderer)
                        continue;
                    hiddenRenderers.Add(renderer);
                    hiddenRendererStates.Add(renderer.enabled);
                    if (renderer.enabled && !source && renderer.sharedMaterial)
                        source = renderer;
                    renderer.enabled = false;
                }
            }
            boulderVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boulderVisual.name = "TerminusBoulderVisual";
            Collider collider = boulderVisual.GetComponent<Collider>();
            if (collider)
                Destroy(collider);
            Renderer boulderRenderer = boulderVisual.GetComponent<Renderer>();
            if (boulderRenderer && source)
            {
                boulderMaterial = new Material(source.sharedMaterial);
                if (boulderMaterial.HasProperty("_Color"))
                    boulderMaterial.SetColor("_Color", new Color(0.36f, 0.34f, 0.33f, 1f));
                if (boulderMaterial.HasProperty("_EmColor"))
                    boulderMaterial.SetColor("_EmColor", Color.black);
                boulderRenderer.sharedMaterial = boulderMaterial;
            }
            float scale = TerminusTuning.BoulderVisualDiameter * SizeScale;
            boulderVisual.transform.localScale = Vector3.one * scale;
            UpdateVisual();
        }

        void UpdateVisual()
        {
            if (!boulderVisual)
                return;
            if (characterBody)
                boulderVisual.transform.position = characterBody.corePosition;
            Vector3 axis = Vector3.Cross(Vector3.up, rollDirection);
            if (axis.sqrMagnitude > 0.0001f)
                boulderVisual.transform.Rotate(axis, currentSpeed * 70f * Time.deltaTime, Space.World);
        }

        void LateUpdate()
        {
            if (ended)
                return;
            UpdateVisual();
        }

        void FinishVisual()
        {
            if (boulderVisual)
                Destroy(boulderVisual);
            boulderVisual = null;
            if (boulderMaterial)
                Destroy(boulderMaterial);
            boulderMaterial = null;
            for (int i = 0; i < hiddenRenderers.Count; i++)
            {
                if (hiddenRenderers[i])
                    hiddenRenderers[i].enabled = hiddenRendererStates[i];
            }
            hiddenRenderers.Clear();
            hiddenRendererStates.Clear();
        }

        public void RefreshAnimation()
        {
        }

        void InterruptOtherActions()
        {
            if (!isAuthority || !skillLocator)
                return;
            GenericSkill[] slots = { skillLocator.primary, skillLocator.secondary, skillLocator.special };
            for (int i = 0; i < slots.Length; i++)
            {
                GenericSkill skill = slots[i];
                if (!skill || !skill.skillDef)
                    continue;
                EntityStateMachine machine = EntityStateMachine.FindByCustomName(gameObject,
                    skill.skillDef.activationStateMachineName);
                if (machine && machine != outer)
                    machine.SetNextStateToMain();
            }
        }

        public override void OnExit()
        {
            FinishVisual();
            GetComponent<TerminusActionLock>()?.End(SkillSlot.Utility);
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
