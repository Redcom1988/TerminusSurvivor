using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.SkillStates
{
    /// <summary>
    /// Alternate Utility: mark a ground node where the player aims, disassemble
    /// backwards through the ultimate explosion clip, teleport to the node,
    /// then reassemble forward and deal arrival damage. With Crush, arrival
    /// becomes a Crush slam.
    /// </summary>
    public class RiftStep : BaseSkillState
    {
        bool started;
        bool teleported;
        bool finished;
        float disassembleDuration;
        float reassembleDuration;
        Vector3 startFoot;
        Vector3 targetFoot;
        Vector3 flatAim;
        float lockAge;

        public bool LocksMovement
        {
            get { return started && !finished; }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            started = false;
            teleported = false;
            finished = false;
            lockAge = 0f;
            disassembleDuration = Mathf.Max(0.05f, TerminusTuning.AbyssalRiftDisassembleDuration);
            reassembleDuration = Mathf.Max(0.05f, TerminusTuning.AbyssalRiftReassembleDuration);
            GetComponent<TerminusActionLock>()?.Begin(SkillSlot.Utility);
            InterruptOtherActions();
            TerminusModelAnimator.ResetCombo(characterBody);
            startFoot = characterBody ? characterBody.footPosition : transform.position;
            if (!FindTargetFoot(startFoot, out targetFoot))
                targetFoot = startFoot;
            Vector3 aim = inputBank ? inputBank.aimDirection : transform.forward;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.0001f)
                aim = transform.forward;
            aim.y = 0f;
            flatAim = aim.sqrMagnitude > 0.0001f ? aim.normalized : transform.forward;
            if (characterDirection)
            {
                characterDirection.moveVector = flatAim;
                characterDirection.forward = flatAim;
            }
            started = true;
            TerminusModelAnimator.PlayAt(characterBody, "FullBody, Override",
                "UltExplodeReverse", 0.05f, 1f);
            LockInPlace();
            if (isAuthority && TerminusEffects.AbyssalRiftNodeFor(characterBody))
            {
                float sizeScale = TerminusSeethingRage.RangeScaleFactor(characterBody);
                float nodeDiameter = TerminusTuning.AbyssalRiftRadius * sizeScale * 2f;
                TerminusEffects.Spawn(TerminusEffects.AbyssalRiftNodeFor(characterBody),
                    targetFoot, Quaternion.identity, nodeDiameter);
            }
            Log.Debug("Abilities", $"Rift Step start from={startFoot} target={targetFoot} " +
                $"disassemble={disassembleDuration:0.##} reassemble={reassembleDuration:0.##}");
        }

        bool FindTargetFoot(Vector3 foot, out Vector3 target)
        {
            target = foot;
            Ray aimRay = GetAimRay();
            float extraDistance;
            Ray ray = CameraRigController.ModifyAimRayIfApplicable(aimRay, gameObject, out extraDistance);
            float range = TerminusTuning.AbyssalRiftRange;
            float best = float.MaxValue;
            bool found = false;
            RaycastHit[] hits = Physics.RaycastAll(ray, range,
                LayerIndex.world.mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    target = hits[i].point;
                    found = true;
                }
            }
            Vector3 flat = ray.direction;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f)
                flat = transform.forward;
            flat.y = 0f;
            flat.Normalize();
            if (!found)
            {
                Vector3 guess = foot + flat * range;
                RaycastHit down;
                if (Physics.Raycast(guess + Vector3.up * 30f, Vector3.down, out down,
                    80f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                    target = down.point;
                else
                    target = new Vector3(guess.x, foot.y, guess.z);
            }
            // Clamp horizontal reach from the body.
            Vector3 delta = target - foot;
            delta.y = 0f;
            if (delta.magnitude > range)
                target = foot + delta.normalized * range;
            // Avoid landing inside a wall between the body and the target.
            RaycastHit wall;
            Vector3 wallFrom = foot + Vector3.up * 1f;
            Vector3 wallTo = target + Vector3.up * 1f;
            if (Physics.Linecast(wallFrom, wallTo, out wall,
                LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
            {
                Vector3 toWall = wall.point - wallFrom;
                toWall.y = 0f;
                if (toWall.sqrMagnitude > 0.01f)
                    target = foot + toWall.normalized * Mathf.Max(0f, toWall.magnitude - 0.6f);
            }
            // Snap the node to the ground under the chosen point.
            RaycastHit ground;
            if (Physics.Raycast(target + Vector3.up * 8f, Vector3.down, out ground,
                40f, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                target = ground.point;
            target.y += 0.1f;
            return true;
        }

        void LockInPlace()
        {
            if (characterMotor)
            {
                characterMotor.moveDirection = Vector3.zero;
                characterMotor.velocity = Vector3.zero;
            }
        }

        public void RefreshAnimation()
        {
            if (!started)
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
            lockAge += Time.fixedDeltaTime;
            if (isAuthority)
                LockInPlace();
            if (!teleported)
            {
                if (fixedAge >= disassembleDuration)
                {
                    teleported = true;
                    if (isAuthority && characterBody)
                    {
                        if (characterDirection)
                        {
                            characterDirection.moveVector = flatAim;
                            characterDirection.forward = flatAim;
                        }
                        TeleportHelper.TeleportBody(characterBody, targetFoot, false);
                        if (characterMotor)
                            characterMotor.velocity = Vector3.zero;
                        TriggerArrivalDamage();
                    }
                    TerminusModelAnimator.Play(characterBody, "FullBody, Override",
                        "UltExplode", 0.05f);
                }
                return;
            }
            if (fixedAge >= disassembleDuration + reassembleDuration)
            {
                finished = true;
                outer.SetNextStateToMain();
            }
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
            float damage = damageStat * coefficient;
            TeamIndex team = characterBody.teamComponent
                ? characterBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result result = new BlastAttack
            {
                attacker = gameObject,
                inflictor = gameObject,
                baseDamage = damage,
                baseForce = 0f,
                radius = radius,
                position = targetFoot,
                procCoefficient = TerminusTuning.AbyssalRiftProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Utility),
                crit = RollCrit(),
                attackerFiltering = AttackerFiltering.NeverHitSelf
            }.Fire();
            GameObject slamEffect = TerminusEffects.AbyssalSlamFor(characterBody);
            if (slamEffect)
                TerminusEffects.Spawn(slamEffect, targetFoot, Quaternion.identity, radius);
            if (crush)
            {
                TerminusEffects.Spawn(TerminusEffects.CrushSlam, targetFoot,
                    Quaternion.identity, sizeScale);
                TerminusEffects.SpawnShake(targetFoot, 1.2f, 0.25f, 60f);
                TerminusSounds.PlayShatterfallImpact(characterBody, targetFoot, 100f);
                Networking.NetServerActions.SendSlam(characterBody, targetFoot, radius,
                    TerminusTuning.CrushStun, result.hitCount, 0, true, false, damage);
            }
            else
            {
                TerminusEffects.SpawnShake(targetFoot, 0.7f, 0.18f, 40f);
                TerminusSounds.PlayShatterfallImpact(characterBody, targetFoot, 60f);
            }
            if (TerminusAbyssalEmpowering.IsEmpowered(characterBody))
            {
                float echoRadius = TerminusTuning.AbyssalRiftRadius * sizeScale;
                float echoDamage = damageStat * TerminusTuning.AbyssalRiftDamageCoefficient *
                    TerminusTuning.AbyssalRiftEmpoweredEchoFraction;
                new BlastAttack
                {
                    attacker = gameObject,
                    inflictor = gameObject,
                    baseDamage = echoDamage,
                    baseForce = 0f,
                    radius = echoRadius,
                    position = startFoot,
                    procCoefficient = TerminusTuning.AbyssalRiftProcCoefficient,
                    teamIndex = team,
                    falloffModel = BlastAttack.FalloffModel.None,
                    damageType = new DamageTypeCombo(DamageType.Generic,
                        DamageTypeExtended.Generic, DamageSource.Utility),
                    crit = false
                }.Fire();
                if (slamEffect)
                    TerminusEffects.Spawn(slamEffect, startFoot, Quaternion.identity, echoRadius);
            }
            Log.Debug("Abilities", $"Rift Step arrival crush={crush} radius={radius:0.##} " +
                $"damage={damage:0.#} hits={result.hitCount} empowered={TerminusAbyssalEmpowering.IsEmpowered(characterBody)}");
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
            if (started)
            {
                TerminusModelAnimator.Play(characterBody, "FullBody, Override", "Empty", 0.1f);
                GetComponent<TerminusActionLock>()?.End(SkillSlot.Utility);
            }
            started = false;
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
