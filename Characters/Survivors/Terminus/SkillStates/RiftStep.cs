using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Utility: hold to place a node where the player aims, release
    /// to disassemble backwards through the ultimate explosion clip, teleport
    /// to the node, then reassemble forward and deal arrival damage. With
    /// Crush, arrival becomes a Crush slam.
    /// </summary>
    public class RiftStep : BaseSkillState
    {
        bool started;
        bool placing;
        bool teleported;
        bool reassembling;
        bool finished;
        bool travelDone;
        float releaseAge = -1f;
        float reassembleStartAge = -1f;
        float travelStartAge = -1f;
        float travelEndAge = -1f;
        Vector3 travelStart;
        Vector3 travelEnd;
        float disassembleDuration;
        float reassembleDuration;
        Vector3 startFoot;
        Vector3 startCore;
        Vector3 targetFoot;
        Vector3 indicatorPoint;
        Vector3 occluderNormal;
        bool targetOccluded;
        float indicatorDiameter;
        GameObject indicator;
        GameObject siphonLoop;
        Vector3 flatAim;
        readonly System.Collections.Generic.List<Renderer> hiddenRenderers =
            new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<bool> hiddenRendererStates =
            new System.Collections.Generic.List<bool>();
        readonly System.Collections.Generic.List<GameObject> travelRocks =
            new System.Collections.Generic.List<GameObject>();

        public bool LocksMovement
        {
            get { return started && !placing && !finished; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            started = false;
            placing = true;
            teleported = false;
            reassembling = false;
            finished = false;
            travelDone = false;
            releaseAge = -1f;
            disassembleDuration = Mathf.Max(0.05f, TerminusTuning.AbyssalRiftDisassembleDuration);
            reassembleDuration = Mathf.Max(0.05f, TerminusTuning.AbyssalRiftReassembleDuration);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Utility);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            startFoot = characterBody ? characterBody.footPosition : transform.position;
            startCore = characterBody ? characterBody.corePosition : transform.position + Vector3.up;
            targetFoot = startCore;
            flatAim = inputBank ? inputBank.aimDirection : transform.forward;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude < 0.0001f)
                flatAim = transform.forward;
            flatAim.y = 0f;
            flatAim.Normalize();
            started = true;
            if (isAuthority)
            {
                UpdateTarget();
                UpdateIndicator();
            }
            Log.Debug("Abilities", $"Rift Step hold start aim={flatAim}");
        }

        void UpdateTarget()
        {
            Ray aimRay = GetAimRay();
            float extraDistance;
            Ray ray = CameraRigController.ModifyAimRayIfApplicable(aimRay, gameObject, out extraDistance);
            float range = TerminusTuning.AbyssalRiftRange;
            if (characterBody && TerminusTalent.Has(characterBody, TerminusTalent.Talent.Crush))
                range *= TerminusTuning.AbyssalRiftCrushRangeMultiplier;
            Vector3 origin = characterBody ? characterBody.corePosition : transform.position;
            Vector3 point = ray.origin + ray.direction * range;
            float bestDistance = float.MaxValue;
            bool found = false;
            Vector3 hitNormal = Vector3.up;
            RaycastHit[] hits = Physics.RaycastAll(ray, range,
                LayerIndex.world.mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance < bestDistance)
                {
                    bestDistance = hits[i].distance;
                    point = hits[i].point;
                    hitNormal = hits[i].normal;
                    found = true;
                }
            }
            Vector3 firstHitPoint = point;
            Vector3 firstHitNormal = hitNormal;
            targetOccluded = false;
            if (!found)
                point = origin + ray.direction.normalized * range;
            Vector3 delta = point - origin;
            if (delta.magnitude > range)
                point = origin + delta.normalized * range;
            if (delta.sqrMagnitude < 0.01f)
                point = origin + ray.direction.normalized * 2f;
            if (!TerminusConfig.RiftStepAirTeleport.Value)
            {
                RaycastHit ground = default(RaycastHit);
                bool grounded = false;
                if (found && hitNormal.y > 0.5f)
                {
                    grounded = true; // Aimed at a walkable ground surface.
                }
                else if (found)
                {
                    // Aimed at a ceiling or wall: try the walkable ground
                    // directly above it (platform top / ledge).
                    if (Physics.Raycast(point + Vector3.up * 8f, Vector3.down,
                        out ground, 10f, LayerIndex.world.mask,
                        QueryTriggerInteraction.Ignore) &&
                        ground.normal.y > 0.5f && ground.point.y > point.y + 0.25f)
                    {
                        point = ground.point;
                        grounded = true;
                        // The real target is behind the ceiling or wall, so the
                        // preview indicator must sit on the visible first hit.
                        targetOccluded = true;
                        occluderNormal = firstHitNormal;
                        indicatorPoint = firstHitPoint + occluderNormal * 0.06f;
                    }
                }
                if (!grounded)
                {
                    grounded = Physics.Raycast(point + Vector3.up * 2f, Vector3.down,
                        out ground, 300f, LayerIndex.world.mask,
                        QueryTriggerInteraction.Ignore) && ground.normal.y > 0.5f;
                    if (!grounded)
                        grounded = Physics.Raycast(point + Vector3.up * 60f, Vector3.down,
                            out ground, 300f, LayerIndex.world.mask,
                            QueryTriggerInteraction.Ignore) && ground.normal.y > 0.5f;
                    if (grounded)
                        point = ground.point;
                }
                if (!grounded)
                    return;
            }
            targetFoot = point;
            if (!targetOccluded)
                indicatorPoint = targetFoot;
            flatAim = ray.direction;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude < 0.0001f)
                flatAim = transform.forward;
            flatAim.y = 0f;
            flatAim.Normalize();
        }

        void UpdateIndicator()
        {
            if (!isAuthority || !characterBody)
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            indicatorDiameter = TerminusTuning.AbyssalRiftRadius * sizeScale * 0.6f;
            GameObject prefab = TerminusEffects.AbyssalRiftIndicatorFor(characterBody);
            if (!prefab)
                return;
            Vector3 point = targetOccluded ? indicatorPoint : targetFoot;
            if (!indicator)
            {
                indicator = TerminusEffects.SpawnAt(prefab, point,
                    Quaternion.identity, Vector3.one * indicatorDiameter);
            }
            else
            {
                indicator.transform.position = point;
                indicator.transform.localScale = Vector3.one * indicatorDiameter;
            }
        }

        void SpawnRiftPulse(Vector3 position, float scaleMultiplier)
        {
            if (!isAuthority || !characterBody)
                return;
            GameObject node = TerminusEffects.AbyssalRiftNodeFor(characterBody);
            if (node)
                TerminusEffects.Spawn(node, position, Quaternion.identity,
                    Mathf.Max(0.6f, indicatorDiameter * scaleMultiplier));
        }

        void DestroyIndicator()
        {
            if (indicator)
                Destroy(indicator);
            indicator = null;
        }

        void BeginDisassemble()
        {
            if (!placing)
                return;
            placing = false;
            releaseAge = fixedAge;
            if (isAuthority && characterBody)
            {
                UpdateTarget();
                if (TerminusEffects.AbyssalRiftNodeFor(characterBody))
                {
                    TerminusEffects.Spawn(TerminusEffects.AbyssalRiftNodeFor(characterBody),
                        targetFoot, Quaternion.identity, indicatorDiameter);
                }
                Log.Debug("Abilities", $"Rift Step release node={targetFoot} diameter={indicatorDiameter:0.##}");
            }
            TerminusModelAnimator.PlayAt(characterBody, "FullBody, Override",
                "UltExplodeReverse", 0.05f, 1f);
            // Dismantle look: orbiting rock layers stay on the model through the
            // reverse animation, the hidden travel and the reassembly.
            SpawnTravelRocks();
            LockInPlace();
            // Channel audio: the Power Siphon loop instead of Reanimate sounds.
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = TerminusSounds.StartSiphonLoop(gameObject);
        }

        void LockInPlace()
        {
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                // Root horizontally only so gravity still works while channeling.
                Vector3 velocity = characterMotor.velocity;
                velocity.x = 0f;
                velocity.z = 0f;
                characterMotor.velocity = velocity;
            }
            if (characterBody)
                characterBody.isSprinting = false;
        }

        public void RefreshAnimation()
        {
            if (!started || placing)
                return;
            if (!teleported)
                TerminusModelAnimator.PlayAt(characterBody, "FullBody, Override",
                    "UltExplodeReverse", 0.05f, 1f);
            else
                TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                    "UltExplode", 0.05f);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!started)
                return;
            if (siphonLoop && characterBody)
                TerminusSounds.UpdateBodyRtpc(siphonLoop, characterBody);
            if (placing)
            {
                if (!isAuthority)
                {
                    // Observers wait for the owner's state to finish; keep a
                    // safety exit so a missed network transition cannot stick.
                    if (fixedAge >= TerminusTuning.AbyssalRiftMaxPlaceDuration +
                        TerminusTuning.AbyssalRiftDisassembleDuration +
                        TerminusTuning.AbyssalRiftReassembleDuration + 2f)
                    {
                        finished = true;
                        outer.SetNextStateToMain();
                    }
                    return;
                }
                UpdateTarget();
                UpdateIndicator();
                if (fixedAge >= TerminusTuning.AbyssalRiftMaxPlaceDuration ||
                    !inputBank || !inputBank.skill3.down)
                {
                    BeginDisassemble();
                }
                return;
            }
            if (isAuthority)
                LockInPlace();
            if (!teleported)
            {
                if (fixedAge >= releaseAge + disassembleDuration)
                {
                    teleported = true;
                    float travelDuration = Mathf.Max(0.05f,
                        TerminusTuning.AbyssalRiftTravelDuration);
                    if (characterBody)
                    {
                        // Rebuild the rock layers after hiding the body renderers
                        // so they stay visible and travel with the invisible body.
                        ClearTravelRocks();
                        HideRenderers();
                        SpawnTravelRocks();
                    }
                    if (isAuthority && characterBody)
                    {
                        if (characterDirection)
                        {
                            characterDirection.moveVector = flatAim;
                            characterDirection.forward = flatAim;
                        }
                        SpawnRiftPulse(startFoot, 1f);
                        TriggerDepartureEcho();
                        // Move the invisible body quickly to the node instead of
                        // hard-teleporting, so the camera follows a fast swipe
                        // instead of cutting to the destination in one frame.
                        travelStart = characterBody.gameObject.transform.position;
                        travelEnd = targetFoot +
                            Vector3.up * TerminusTuning.AbyssalRiftGroundClearance;
                        travelStartAge = fixedAge;
                        travelEndAge = fixedAge + travelDuration;
                        reassembleStartAge = travelEndAge;
                        if (characterMotor)
                            characterMotor.velocity = Vector3.zero;
                    }
                    else
                    {
                        reassembleStartAge = fixedAge + travelDuration;
                    }
                }
                return;
            }
            if (!reassembling)
            {
                if (!travelDone)
                {
                    UpdateTravel();
                    if (fixedAge < travelEndAge)
                        return;
                    travelDone = true;
                    if (isAuthority && characterBody)
                    {
                        // Snap exactly at the arrival point and clear physics state.
                        TeleportHelper.TeleportBody(characterBody, travelEnd, false);
                        if (characterMotor)
                            characterMotor.velocity = Vector3.zero;
                    }
                }
                if (fixedAge < reassembleStartAge)
                    return;
                reassembling = true;
                DestroyIndicator();
                RestoreRenderers();
                TerminusSounds.StopSiphonLoop(siphonLoop);
                siphonLoop = null;
                TerminusSounds.PlayRiftLand(characterBody, targetFoot);
                SpawnRiftPulse(targetFoot, 1f);
                TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                    "UltExplode", 0.05f);
                if (isAuthority && characterBody)
                    TriggerArrivalDamage();
                return;
            }
            if (fixedAge >= reassembleStartAge + reassembleDuration)
            {
                ClearTravelRocks();
                finished = true;
                outer.SetNextStateToMain();
            }
        }

        void UpdateTravel()
        {
            if (!isAuthority || !characterBody || travelEndAge <= travelStartAge)
                return;
            float t = Mathf.Clamp01((fixedAge - travelStartAge) /
                Mathf.Max(0.01f, travelEndAge - travelStartAge));
            // Ease in and out so the camera starts and stops without a jolt.
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.Lerp(travelStart, travelEnd, eased);
            if (characterMotor)
            {
                characterMotor.velocity = Vector3.zero;
                characterMotor.Motor.SetPosition(position, true);
            }
            else
            {
                characterBody.gameObject.transform.position = position;
            }
        }

        void SpawnTravelRocks()
        {
            if (!characterBody)
                return;
            Transform parent = characterBody.modelLocator && characterBody.modelLocator.modelTransform
                ? characterBody.modelLocator.modelTransform : characterBody.gameObject.transform;
            GameObject rock = TerminusEffects.AbyssalRiftRocksFor(characterBody);
            if (!parent || !rock)
                return;
            float scale = 0.5f * Mathf.Max(1f, characterBody.currentScale);
            for (int i = 0; i < 3; i++)
            {
                Quaternion rotation = Quaternion.Euler(0f, i * 120f, 0f);
                GameObject layer = TerminusEffects.SpawnAttached(rock, parent,
                    Vector3.zero, rotation, scale + i * 0.05f);
                if (layer)
                    travelRocks.Add(layer);
            }
        }

        void ClearTravelRocks()
        {
            for (int i = 0; i < travelRocks.Count; i++)
            {
                if (travelRocks[i])
                    UnityEngine.Object.Destroy(travelRocks[i]);
            }
            travelRocks.Clear();
        }

        void HideRenderers()
        {
            RestoreRenderers();
            if (!characterBody)
                return;
            Transform model = characterBody.modelLocator && characterBody.modelLocator.modelTransform
                ? characterBody.modelLocator.modelTransform : null;
            if (!model)
                return;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (!renderer)
                    continue;
                hiddenRenderers.Add(renderer);
                hiddenRendererStates.Add(renderer.enabled);
                renderer.enabled = false;
            }
        }

        void RestoreRenderers()
        {
            for (int i = 0; i < hiddenRenderers.Count; i++)
            {
                if (hiddenRenderers[i])
                    hiddenRenderers[i].enabled = hiddenRendererStates[i];
            }
            hiddenRenderers.Clear();
            hiddenRendererStates.Clear();
        }

        void TriggerArrivalDamage()
        {
            if (!isAuthority || !characterBody)
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            bool crush = TerminusTalent.Has(characterBody, TerminusTalent.Talent.Crush);
            float radius = (crush ? TerminusTuning.CrushRadius : TerminusTuning.AbyssalRiftRadius) * sizeScale;
            float coefficient = crush
                ? TerminusTuning.AbyssalRiftCrushDamageCoefficient
                : TerminusTuning.AbyssalRiftDamageCoefficient;
            float damage = damageStat * coefficient *
                TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody);
            Vector3 explosionPosition = characterBody.corePosition;
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = radius,
                position = explosionPosition,
                procCoefficient = TerminusTuning.AbyssalRiftProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Utility),
                crit = RollCrit(),
                attackerFiltering = AttackerFiltering.NeverHitSelf
            }.Fire();
            SlowEnemies(explosionPosition, radius, team, TerminusTuning.AbyssalRiftSlowDuration);
            TerminusFleeting.Apply(characterBody, radius, sizeScale,
                TerminusTuning.AbyssalRiftSlowDuration);
            GameObject slamEffect = TerminusEffects.AbyssalSlamFor(characterBody);
            if (slamEffect)
                TerminusEffects.Spawn(slamEffect, explosionPosition, Quaternion.identity, radius);
            if (crush)
            {
                TerminusEffects.Spawn(TerminusEffects.CrushSlam, explosionPosition,
                    Quaternion.identity, sizeScale);
                TerminusEffects.SpawnShake(explosionPosition, 1.2f, 0.25f, 60f);
                TerminusSounds.PlayShatterfallImpact(characterBody, explosionPosition, 100f);
                Networking.NetServerActions.SendSlam(characterBody, targetFoot, radius,
                    TerminusTuning.CrushStun, result.hitCount, 0, true, false, damage);
            }
            else
            {
                TerminusEffects.SpawnShake(explosionPosition, 0.7f, 0.18f, 40f);
                TerminusSounds.PlayShatterfallImpact(characterBody, explosionPosition, 60f);
            }
            Log.Debug("Abilities", $"Rift Step arrival crush={crush} radius={radius:0.##} " +
                $"damage={damage:0.#} hits={result.hitCount} center={explosionPosition} " +
                $"empowered={TerminusAbyssalEmpowering.IsEmpowered(characterBody)}");
        }

        void TriggerDepartureEcho()
        {
            if (!isAuthority || !characterBody || !TerminusAbyssalEmpowering.IsEmpowered(characterBody))
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            float radius = TerminusTuning.AbyssalRiftRadius * sizeScale;
            float damage = damageStat * TerminusTuning.AbyssalRiftDamageCoefficient *
                TerminusTuning.AbyssalRiftEmpoweredEchoFraction *
                TerminusAbyssalEmpowering.RitualDamageMultiplier(characterBody);
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = radius,
                position = startCore,
                procCoefficient = TerminusTuning.AbyssalRiftProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Utility),
                crit = false
            }.Fire();
            PullAndSlowEnemies(startCore, radius, team, TerminusTuning.AbyssalRiftSlowDuration);
            TerminusFleeting.Apply(characterBody, radius, sizeScale,
                TerminusTuning.AbyssalRiftSlowDuration);
            GameObject effect = TerminusEffects.AbyssalDismissalExplosionFor(characterBody);
            if (effect)
                TerminusEffects.Spawn(effect, startCore, Quaternion.identity,
                    Mathf.Max(0.5f, radius / TerminusTuning.AbyssalDismissalExplosionRadius));
            TerminusEffects.SpawnShake(startCore, 0.8f, 0.22f, 50f);
            TerminusAbyssalEnergyMeter.RefundEmpoweredExtraHits(characterBody, result.hitCount);
            Log.Debug("Abilities", $"Rift Step departure echo radius={radius:0.##} " +
                $"damage={damage:0.#} hits={result.hitCount}");
        }

        void PullAndSlowEnemies(Vector3 position, float radius, TeamIndex team, float duration)
        {
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == healthComponent ||
                    seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                if (duration > 0f)
                    health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, duration);
                CharacterMotor motor = health.body.characterMotor;
                if (!motor)
                    continue;
                Vector3 pull = position - health.body.corePosition;
                pull.y = 0f;
                if (pull.sqrMagnitude < 0.01f)
                    pull = Vector3.up;
                pull = (pull.normalized + Vector3.up * 0.2f).normalized;
                motor.ApplyForce(pull * TerminusTuning.AbyssalRiftEchoPullForce, true, false);
            }
        }

        void SlowEnemies(Vector3 position, float radius, TeamIndex team, float duration)
        {
            if (duration <= 0f)
                return;
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == healthComponent ||
                    seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, duration);
            }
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
                EntityStateMachine machine = EntityStateMachine.FindByCustomName(
                    gameObject, skill.skillDef.activationStateMachineName);
                if (machine && machine != outer)
                    machine.SetNextStateToMain();
            }
        }

        public override void OnExit()
        {
            DestroyIndicator();
            ClearTravelRocks();
            RestoreRenderers();
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
            if (started)
            {
                if (!placing)
                    TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
                GetComponent<TerminusActionLock>()?.End(SkillSlot.Utility);
            }
            started = false;
            base.OnExit();
        }

        void OnDestroy()
        {
            ClearTravelRocks();
            RestoreRenderers();
            TerminusSounds.StopSiphonLoop(siphonLoop);
            siphonLoop = null;
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
