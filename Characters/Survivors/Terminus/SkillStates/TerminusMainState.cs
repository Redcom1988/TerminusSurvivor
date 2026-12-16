using EntityStates;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.SkillStates
{
    public class TerminusMainState : GenericCharacterMain
    {
        // Same approach as DrogozSurvivor's DrogozMainState: the model always
        // faces the player's look direction, and the aim layer follows the pitch.
        const float AimPitchDeadZone = 3f;
        const float AimPitchRange = 70f;
        const float AimYawRange = 80f;

        Animator animator;
        int aimLayerIndex = -1;
        Vector2 smoothedAim;
        float aimWeight;
        bool initialized;
        Vector2 smoothedMove;
        float lastMomentumRtpc = -1f;

        public override void OnEnter()
        {
            base.OnEnter();
            animator = TerminusModelAnimator.Get(characterBody);
            aimLayerIndex = -1;
            initialized = false;
            if (animator)
            {
                animator.enabled = true;
                animator.speed = 1f;
                TerminusModelAnimator.RestoreLayers(characterBody);
                for (int i = 0; i < animator.layerCount; i++)
                {
                    if (animator.GetLayerName(i) == "Aim")
                    {
                        aimLayerIndex = i;
                        break;
                    }
                }
            }
        }

        public override void HandleMovements()
        {
            base.HandleMovements();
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
            UpdateAim();
            UpdateDeath();
            LogModelState();
        }

        bool deathPlayed;

        void UpdateLocomotionParams()
        {
            Vector3 move = inputBank ? inputBank.moveVector : Vector3.zero;
            // Terminus always faces the aim direction, so measure strafing
            // against the flat aim direction. This keeps MoveX = +/-1 for
            // left/right runs even if the model base is still turning.
            Quaternion facing = GetFacingTransform().rotation;
            Vector3 flatAim = inputBank ? inputBank.aimDirection : Vector3.zero;
            flatAim.y = 0f;
            if (flatAim.sqrMagnitude > 0.0001f)
                facing = Quaternion.LookRotation(flatAim.normalized, Vector3.up);
            Vector3 localMove = Quaternion.Inverse(facing) * move;
            localMove.y = 0f;
            float amount = Mathf.Clamp01(localMove.magnitude);
            if (localMove.sqrMagnitude > 0.0001f)
                localMove.Normalize();

            // Smooth the blend so idle to walk does not snap.
            Vector2 target = new Vector2(localMove.x, localMove.z) * amount;
            smoothedMove = Vector2.MoveTowards(smoothedMove, target, Time.deltaTime * 6f);

            animator.SetFloat("MoveX", smoothedMove.x);
            animator.SetFloat("MoveY", smoothedMove.y);
            // Bigger and heavier means the walk cycle plays slower.
            animator.SetFloat("LocomotionSpeed", 1f / Mathf.Max(1f, TerminusSeethingRage.RangeScaleFactor(characterBody)));
            animator.SetBool("Moving", amount > 0.05f);
            animator.SetBool("Grounded", characterMotor.isGrounded);
            animator.SetFloat("VerticalSpeed", characterMotor.velocity.y);
            if (!characterMotor.isGrounded)
            {
                float momentum = Mathf.Clamp01(Mathf.Abs(characterMotor.velocity.y) / 30f) * 100f;
                if (!Mathf.Approximately(momentum, lastMomentumRtpc))
                {
                    lastMomentumRtpc = momentum;
                    TerminusSounds.SetRTPC("VerticalMomentum", momentum);
                }
            }
            UpdateTurnAnimation(amount);
            UpdateFootsteps(amount);
            UpdateJumpAndLand();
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
                TerminusSounds.PlayJump(position);
            else if (!wasGroundedForFx && grounded)
            {
                // Landing volume follows how fast he was falling (0-100).
                TerminusSounds.SetRTPC("VerticalMomentum",
                    Mathf.Clamp01(lastFallSpeed / 30f) * 100f);
                TerminusSounds.PlayLand(position);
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
                Log.Message($"Foot debug: l={(leftBone ? leftBone.position.y.ToString("0.##") : "none")} " +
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
            Log.Message($"Footstep fired: {side} scale={scale:0.##}");
            Vector3 soundPosition = characterBody ? characterBody.corePosition : transform.position;
            TerminusSounds.PlayWalk(soundPosition);
            float heavyVolume = 0.3f + 0.7f * Mathf.Clamp01((scale - 1f) / 2.2f);
            TerminusSounds.PlayArmorHeavy(soundPosition, heavyVolume);
            TerminusEffects.SpawnShake(soundPosition, 0.195f * scale, 0.12f, 40f);
        }

        const float TurnSpeedThreshold = 120f;
        float lastFacingYaw;
        float smoothedYawSpeed;
        bool turnYawInitialized;

        void UpdateTurnAnimation(float moveAmount)
        {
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

        void UpdateAim()
        {
            if (!inputBank)
                return;

            Vector3 aimDirection = inputBank.aimDirection;
            float aimLength = aimDirection.magnitude;
            Vector2 targetAim = Vector2.zero;
            if (aimLength > 0.001f)
            {
                float pitch = Mathf.Asin(Mathf.Clamp(aimDirection.y / aimLength, -1f, 1f)) * Mathf.Rad2Deg;
                float blendPitch = Mathf.Abs(pitch) <= AimPitchDeadZone ? 0f :
                    (pitch - Mathf.Sign(pitch) * AimPitchDeadZone) / (AimPitchRange - AimPitchDeadZone);

                Vector3 localAim = GetFacingTransform().InverseTransformDirection(aimDirection);
                float yaw = Mathf.Atan2(localAim.x, localAim.z) * Mathf.Rad2Deg;
                float blendYaw = Mathf.Clamp(yaw / AimYawRange, -1f, 1f);
                targetAim = new Vector2(blendYaw, Mathf.Clamp(blendPitch, -1f, 1f));
            }

            if (!initialized)
            {
                smoothedAim = targetAim;
                initialized = true;
            }

            smoothedAim = Vector2.MoveTowards(smoothedAim, targetAim, Time.deltaTime * 4f);
            float targetWeight = aimLength > 0.001f ? 1f : 0f;
            aimWeight = Mathf.MoveTowards(aimWeight, targetWeight, Time.deltaTime * 8f);

            animator.SetFloat("AimX", smoothedAim.x);
            animator.SetFloat("AimY", smoothedAim.y);
            animator.SetFloat("AimWeight", aimWeight);

            if (aimLayerIndex >= 0)
            {
                // Never blend aim with a swing or blast: those layers own the
                // upper body while they play.
                float layerWeight = aimWeight;
                int fullBodyLayer = animator.GetLayerIndex("FullBody, Override");
                int gestureLayer = animator.GetLayerIndex("Gesture, Override");
                if (fullBodyLayer >= 0 && !animator.GetCurrentAnimatorStateInfo(fullBodyLayer).IsName("Empty"))
                    layerWeight = 0f;
                if (gestureLayer >= 0 && !animator.GetCurrentAnimatorStateInfo(gestureLayer).IsName("Empty"))
                    layerWeight = 0f;
                // The left/right/diagonal clips already keep chest and head on
                // the aim direction while the legs strafe. The neutral Aim
                // pose would pull the torso back toward the hips, so fade the
                // layer out during sideways movement and let the clip play.
                float strafeAmount = Mathf.Clamp01(Mathf.Abs(smoothedMove.x) * 1.5f);
                layerWeight *= 1f - strafeAmount;
                animator.SetLayerWeight(aimLayerIndex, layerWeight);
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
