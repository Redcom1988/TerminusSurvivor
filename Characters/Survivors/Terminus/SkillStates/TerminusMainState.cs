using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    public class TerminusMainState : GenericCharacterMain
    {
        Animator animator;
        TerminusApoptosis apoptosis;
        Vector2 smoothedMove;

        public override void OnEnter()
        {
            base.OnEnter();
            animator = TerminusModelAnimator.Get(characterBody);
            apoptosis = GetComponent<TerminusApoptosis>();
            if (animator)
            {
                animator.enabled = true;
                animator.speed = 1f;
                // A stun can end during Reanimate. Do not clear the Reanimate
                // full-body clip by restoring the layers at that moment.
                if (!apoptosis || !apoptosis.IsReanimating)
                {
                    TerminusModelAnimator.RestoreLayers(characterBody);
                    RefreshActiveSkillAnimations();
                }
            }
        }

        public override void HandleMovements()
        {
            if (apoptosis && apoptosis.IsReanimating)
            {
                if (characterMotor)
                {
                    characterMotor.moveDirection = Vector3.zero;
                    characterMotor.velocity = Vector3.zero;
                }
                return;
            }
            EntityStateMachine weaponMachine = EntityStateMachine.FindByCustomName(gameObject, "Weapon");
            SeismicCleave cleave = weaponMachine ? weaponMachine.state as SeismicCleave : null;
            if (cleave != null && cleave.LockMovement)
            {
                if (characterMotor)
                    characterMotor.moveDirection = Vector3.zero;
                return;
            }
            EntityStateMachine specialMachine = EntityStateMachine.FindByCustomName(gameObject, "Special");
            UndyingOath oath = specialMachine ? specialMachine.state as UndyingOath : null;
            AbyssalRitual ritual = specialMachine ? specialMachine.state as AbyssalRitual : null;
            if ((oath != null && oath.IsKneeling) || (ritual != null && ritual.IsChanneling))
            {
                if (characterMotor)
                {
                    characterMotor.moveDirection = Vector3.zero;
                    // Root only horizontal movement. Keep vertical velocity so
                    // gravity still works if Oath is used while airborne.
                    Vector3 velocity = characterMotor.velocity;
                    velocity.x = 0f;
                    velocity.z = 0f;
                    characterMotor.velocity = velocity;
                }
                return;
            }
            EntityStateMachine utilityMachine = EntityStateMachine.FindByCustomName(gameObject, "Utility");
            RiftStep rift = utilityMachine ? utilityMachine.state as RiftStep : null;
            if (rift != null && rift.LocksMovement)
            {
                if (characterMotor)
                {
                    characterMotor.moveDirection = Vector3.zero;
                    // Keep vertical velocity so gravity still applies while channeling.
                    Vector3 velocity = characterMotor.velocity;
                    velocity.x = 0f;
                    velocity.z = 0f;
                    characterMotor.velocity = velocity;
                }
                return;
            }
            base.HandleMovements();
            // Firing a Calamity Blast or Supernova volley holds Terminus out of
            // sprint. GenericCharacterMain may re-enable sprint from held input
            // each frame, so clear it after base handling.
            EntityStateMachine secondaryMachine = EntityStateMachine.FindByCustomName(gameObject, "Secondary");
            if (secondaryMachine && characterBody &&
                (secondaryMachine.state is CalamityBlast || secondaryMachine.state is CalamitySupernova))
                characterBody.isSprinting = false;
            if (!characterDirection || !inputBank)
                return;

            // Face the aim direction at all times. The body only turns on yaw;
            // the torso follows the pitch through the masked Aim layer.
            Vector3 modelFacing = inputBank.aimDirection;
            modelFacing.y = 0f;
            if (modelFacing.sqrMagnitude < 0.0001f)
                return;
            modelFacing.Normalize();
            characterDirection.moveVector = modelFacing;
        }

        public override void Update()
        {
            base.Update();
            if (!animator || !characterMotor || !characterBody)
                return;

            UpdateLocomotionParams();
            UpdateDeath();
            LogModelState();
        }

        bool deathPlayed;

        void RefreshActiveSkillAnimations()
        {
            // Stun recovery returns Body to main, and RestoreLayers cleared
            // every override layer. Replay the clip of any skill that is still
            // active so its animation does not vanish after the stun.
            EntityStateMachine machine = EntityStateMachine.FindByCustomName(gameObject, "Weapon");
            if (machine && machine.state is MassacreAxe axe)
                axe.RefreshAnimation();
            if (machine && machine.state is SeismicCleave cleave)
                cleave.RefreshAnimation();
            machine = EntityStateMachine.FindByCustomName(gameObject, "Secondary");
            if (machine && machine.state is CalamityBlast blast)
                blast.RefreshAnimation();
            machine = EntityStateMachine.FindByCustomName(gameObject, "Utility");
            if (machine && machine.state is Shatterfall shatterfall)
                shatterfall.RefreshAnimation();
            if (machine && machine.state is RiftStep rift)
                rift.RefreshAnimation();
            machine = EntityStateMachine.FindByCustomName(gameObject, "Special");
            if (machine && machine.state is PowerSiphon siphon)
                siphon.RefreshAnimation();
            if (machine && machine.state is UndyingOath oath)
                oath.RefreshAnimation();
            if (machine && machine.state is AbyssalRitual ritual)
                ritual.RefreshAnimation();
        }

        void UpdateLocomotionParams()
        {
            // MoveX/MoveY are driven every frame by TerminusCameraFacing so
            // walking and strafing also work during attack states.
            float amount = inputBank ? Mathf.Clamp01(inputBank.moveVector.magnitude) : 0f;
            if (apoptosis && apoptosis.IsReanimating)
                amount = 0f;
            // Bigger and heavier means the walk cycle plays slower.
            animator.SetFloat("LocomotionSpeed", 1f / Mathf.Max(1f, TerminusSeethingRage.RangeScaleFactor(characterBody)));
            animator.SetBool("Moving", amount > 0.05f);
            UpdateMoveBlend();
            animator.SetBool("Grounded", characterMotor.isGrounded);
            animator.SetFloat("VerticalSpeed", characterMotor.velocity.y);
            UpdateTurnAnimation(amount);
            UpdateFootsteps(amount);
            UpdateJumpAndLand();
        }

        void UpdateMoveBlend()
        {
            if (!animator || !inputBank)
                return;
            Vector3 aim = inputBank.aimDirection;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.0001f)
                aim = characterDirection ? characterDirection.forward : transform.forward;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.0001f)
                return;
            aim.Normalize();
            Vector3 move = inputBank.moveVector;
            Vector3 localMove = Quaternion.Inverse(Quaternion.LookRotation(aim, Vector3.up)) * move;
            localMove.y = 0f;
            float moveAmount = Mathf.Clamp01(localMove.magnitude);
            if (localMove.sqrMagnitude > 0.0001f)
                localMove.Normalize();
            Vector2 target = new Vector2(localMove.x, localMove.z) * moveAmount;
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 14f);
            smoothedMove = Vector2.Lerp(smoothedMove, target, blend);
            if (smoothedMove.sqrMagnitude > 1f)
                smoothedMove.Normalize();
            animator.SetFloat("MoveX", smoothedMove.x);
            animator.SetFloat("MoveY", smoothedMove.y);
        }

        bool wasGroundedForFx = true;
        float lastFallSpeed;

        void UpdateJumpAndLand()
        {
            if (!characterMotor)
                return;
            bool grounded = characterMotor.isGrounded;
            float verticalSpeed = characterMotor.velocity.y;
            Vector3 position = characterBody ? characterBody.corePosition : transform.position;

            if (wasGroundedForFx && !grounded && verticalSpeed > 0.5f)
                TerminusSounds.PlayJump(characterBody, position);
            else if (!wasGroundedForFx && grounded)
            {
                // Landing volume follows how fast he was falling (0-100).
                float landMomentum = Mathf.Clamp01(lastFallSpeed / 30f) * 100f;
                TerminusSounds.PlayLand(characterBody, position, landMomentum);
                float scale = TerminusSeethingRage.RangeScaleFactor(characterBody);
                Vector3 groundPosition = characterBody ? characterBody.footPosition : position;
                // Vanilla effects must be spawned through EffectManager, or their
                // particle systems never start.
                EffectManager.SpawnEffect(TerminusEffects.FootstepDust,
                    new EffectData { origin = groundPosition, scale = 0.6f * scale }, true);
                TerminusEffects.SpawnShake(position, 0.3f * scale, 0.15f, 40f);
                lastFallSpeed = 0f;
            }

            if (!grounded && verticalSpeed < 0f)
                lastFallSpeed = Mathf.Max(lastFallSpeed, -verticalSpeed);
            wasGroundedForFx = grounded;
        }

        bool leftContact;
        bool rightContact;
        bool moving;
        float lastStepTime;
        const float MinStepInterval = 0.15f;

        Transform FootBone(string side)
        {
            Transform toe = TerminusModelAnimator.FindBone(characterBody, side + "_toe0");
            return toe ? toe : TerminusModelAnimator.FindBone(characterBody, side + "_foot");
        }

        // Foot contact from the bone itself, instead of guessing from the clip phase.
        void UpdateFootsteps(float moveAmount)
        {
            if (!characterMotor || !characterMotor.isGrounded || moveAmount <= 0.05f)
            {
                moving = false;
                leftContact = false;
                rightContact = false;
                return;
            }

            bool left = FootContact(FootBone("l"));
            bool right = FootContact(FootBone("r"));
            if (!moving)
            {
                // Seed the contacts so feet already on the ground do not fire.
                moving = true;
                leftContact = left;
                rightContact = right;
                return;
            }

            bool canFire = Time.time - lastStepTime >= MinStepInterval;
            if (canFire && left && !leftContact)
            {
                lastStepTime = Time.time;
                PlayStep("l");
            }
            else if (canFire && right && !rightContact)
            {
                lastStepTime = Time.time;
                PlayStep("r");
            }
            leftContact = left;
            rightContact = right;

            if (Time.time - lastFootDebug >= 1f)
            {
                lastFootDebug = Time.time;
                Transform leftBone = FootBone("l");
                Transform rightBone = FootBone("r");
                Log.Debug("Anim", $"Foot debug: l={(leftBone ? leftBone.position.y.ToString("0.##") : "none")} " +
                    $"r={(rightBone ? rightBone.position.y.ToString("0.##") : "none")} " +
                    $"bodyFoot={characterBody.footPosition.y:0.##} contactL={left} contactR={right}");
            }
        }

        float lastFootDebug;

        bool FootContact(Transform foot)
        {
            if (!foot)
                return false;
            // Start a metre above the foot and treat anything within half a
            // metre of ground as planted.
            const float probeUp = 1f;
            const float contactRange = 0.5f;
            return Physics.Raycast(foot.position + Vector3.up * probeUp, Vector3.down,
                probeUp + contactRange + TerminusTuning.FootstepContactHeight,
                LayerIndex.world.mask | LayerIndex.defaultLayer.mask, QueryTriggerInteraction.Ignore);
        }

        void PlayStep(string side)
        {
            float scale = TerminusSeethingRage.RangeScaleFactor(characterBody);
            Log.Debug("Audio", $"Footstep fired: {side} scale={scale:0.##}");
            Vector3 soundPosition = characterBody ? characterBody.corePosition : transform.position;
            TerminusSounds.PlayWalk(characterBody, soundPosition);
            float heavyVolume = 0.3f + 0.7f * Mathf.Clamp01((scale - 1f) / 2.2f);
            TerminusSounds.PlayArmorHeavy(characterBody, soundPosition, heavyVolume);
            TerminusEffects.SpawnShake(soundPosition, 0.195f * scale, 0.12f, 40f);
        }

        const float TurnSpeedThreshold = 120f;
        float lastFacingYaw;
        float smoothedYawSpeed;
        bool turnYawInitialized;

        void UpdateTurnAnimation(float moveAmount)
        {
            if (TerminusConfig.TurnAnimations == null || !TerminusConfig.TurnAnimations.Value)
            {
                animator.SetBool("TurnLeft", false);
                animator.SetBool("TurnRight", false);
                return;
            }
            float yaw = GetFacingTransform().eulerAngles.y;
            if (!turnYawInitialized)
            {
                lastFacingYaw = yaw;
                turnYawInitialized = true;
            }

            float yawStep = Mathf.DeltaAngle(lastFacingYaw, yaw);
            lastFacingYaw = yaw;
            float instantYawSpeed = Time.deltaTime > 0.0001f ? yawStep / Time.deltaTime : 0f;
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 12f);
            smoothedYawSpeed = Mathf.Lerp(smoothedYawSpeed, instantYawSpeed, blend);

            bool turningStill = characterMotor.isGrounded && moveAmount <= 0.05f &&
                Mathf.Abs(smoothedYawSpeed) >= TurnSpeedThreshold;
            animator.SetBool("TurnLeft", turningStill && smoothedYawSpeed < 0f);
            animator.SetBool("TurnRight", turningStill && smoothedYawSpeed > 0f);
        }

        void UpdateDeath()
        {
            if (deathPlayed || !healthComponent || healthComponent.alive)
                return;
            deathPlayed = true;
            TerminusModelAnimator.PlayDeath(characterBody);
        }

        float lastModelLog;

        void LogModelState()
        {
            if (Time.time - lastModelLog < 3f)
                return;
            lastModelLog = Time.time;
            ModelLocator locator = characterBody ? characterBody.modelLocator : null;            Transform model = locator ? locator.modelTransform : null;
            Transform cameraPivot = characterBody
                ? characterBody.gameObject.transform.Find("CameraPivot") : null;
            Log.Debug("Model",
                $"core={characterBody.corePosition} modelPos={(model ? model.position.ToString() : "none")} " +
                $"modelScale={(model ? model.lossyScale.y : 0f):0.###} " +
                $"pivot={(cameraPivot ? cameraPivot.position.y : 0f):0.##} " +
                $"capsuleTop={(characterMotor ? characterMotor.capsuleHeight : 0f):0.##} " +
                $"dirMove={(characterDirection ? characterDirection.moveVector.ToString() : "none")} " +
                $"aim={(inputBank ? inputBank.aimDirection.ToString() : "none")} " +
                $"inputMove={(inputBank ? inputBank.moveVector.ToString() : "none")} " +
                $"moveX={(animator ? animator.GetFloat("MoveX") : 0f):0.##} moveY={(animator ? animator.GetFloat("MoveY") : 0f):0.##} " +
                $"server={UnityEngine.Networking.NetworkServer.active} client={UnityEngine.Networking.NetworkClient.active} " +
                $"auth={isAuthority} scale={characterBody.currentScale:0.##} apop={characterBody.GetComponent<TerminusApoptosis>()?.apoptosis ?? 0f:0.#} " +
                AnimatorDiagnostics());

            string AnimatorDiagnostics()
            {
                if (!animator)
                    return "animator=none";
                System.Text.StringBuilder builder = new System.Text.StringBuilder();
                builder.Append("layers=");
                for (int i = 0; i < animator.layerCount; i++)
                {
                    AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(i);
                    builder.Append(animator.GetLayerName(i)).Append(':')
                        .Append(animator.GetLayerWeight(i).ToString("0.##")).Append(':')
                        .Append(state.normalizedTime.ToString("0.##")).Append(' ');
                }
                return builder.ToString();
            }
        }

        Transform GetFacingTransform()
        {
            if (characterBody && characterBody.modelLocator && characterBody.modelLocator.modelBaseTransform)
                return characterBody.modelLocator.modelBaseTransform;
            return characterBody ? characterBody.gameObject.transform : transform;
        }
    }
}
