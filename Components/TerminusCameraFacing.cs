using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Drives facing, locomotion blend and the torso aim layer for the Terminus
    /// model in every state. The body root always faces the crosshair. Strafe
    /// clips keep their authored hips/legs while their upper body stays forward.
    /// During attacks the Gesture layer plays the arms, and the Aim layer keeps
    /// the chest on the crosshair.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TerminusCameraFacing : MonoBehaviour
    {
        const float AimPitchDeadZone = 3f;
        const float AimPitchRange = 70f;

        CharacterBody body;
        CharacterDirection direction;
        InputBankTest inputBank;
        Animator animator;
        Transform pelvis;
        Quaternion pelvisRestRelative;
        bool hasPelvisRestPose;
        float pelvisBlend;
        int aimLayerIndex = -1;
        Vector2 smoothedMove;
        Vector2 smoothedAim;
        float aimWeight;
        float layerBlend;
        bool aimInitialized;
        bool originalAlwaysAim;
        bool forcedAim;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            direction = GetComponent<CharacterDirection>();
            inputBank = GetComponent<InputBankTest>();
            originalAlwaysAim = body && body.alwaysAim;
            CacheAnimator();
        }

        void CacheAnimator()
        {
            animator = TerminusModelAnimator.Get(body);
            aimLayerIndex = animator ? animator.GetLayerIndex("Aim") : -1;
            pelvis = animator ? FindTransform(animator.transform, "pelvis") : null;
            if (pelvis)
                CachePelvisRestPose();
        }

        void CachePelvisRestPose()
        {
            if (!pelvis || !body || !body.modelLocator || !body.modelLocator.modelTransform)
                return;
            Transform model = body.modelLocator.modelTransform;
            // Use the mesh bind pose, not the live animated pose from Awake.
            // The live pose can already have a yaw offset, which biases the lock.
            SkinnedMeshRenderer[] renderers =
                model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer renderer = renderers[i];
                Mesh mesh = renderer.sharedMesh;
                if (!mesh || renderer.bones == null || mesh.bindposes == null ||
                    renderer.bones.Length != mesh.bindposes.Length)
                    continue;
                for (int boneIndex = 0; boneIndex < renderer.bones.Length; boneIndex++)
                {
                    if (renderer.bones[boneIndex] != pelvis)
                        continue;
                    Matrix4x4 bindWorld = renderer.transform.localToWorldMatrix *
                        mesh.bindposes[boneIndex].inverse;
                    pelvisRestRelative = Quaternion.Inverse(model.rotation) * bindWorld.rotation;
                    hasPelvisRestPose = true;
                    return;
                }
            }
            pelvisRestRelative = Quaternion.Inverse(model.rotation) * pelvis.rotation;
            hasPelvisRestPose = true;
        }

        static Transform FindTransform(Transform root, string name)
        {
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindTransform(root.GetChild(i), name);
                if (found)
                    return found;
            }
            return null;
        }

        void Update()
        {
            if (!body || !body.healthComponent || !body.healthComponent.alive)
            {
                RestoreAim();
                return;
            }

            if (Util.HasEffectiveAuthority(body.gameObject))
            {
                if (!forcedAim)
                {
                    originalAlwaysAim = body.alwaysAim;
                    forcedAim = true;
                }
                body.alwaysAim = true;
            }
            else
            {
                RestoreAim();
            }
        }

        void LateUpdate()
        {
            if (!body || !body.healthComponent || !body.healthComponent.alive)
                return;
            if (!animator)
            {
                CacheAnimator();
                if (!animator)
                    return;
            }
            TerminusApoptosis apoptosis = body.GetComponent<TerminusApoptosis>();
            bool frozen = apoptosis && apoptosis.IsReanimating;
            if (!frozen)
            {
                EntityStateMachine specialMachine = EntityStateMachine.FindByCustomName(body.gameObject, "Special");
                TerminusSurvivor.SkillStates.UndyingOath oath = specialMachine
                    ? specialMachine.state as TerminusSurvivor.SkillStates.UndyingOath : null;
                TerminusSurvivor.SkillStates.AbyssalRitual ritual = specialMachine
                    ? specialMachine.state as TerminusSurvivor.SkillStates.AbyssalRitual : null;
                if ((oath != null && oath.IsKneeling) || (ritual != null && ritual.IsChanneling))
                    frozen = true;
                EntityStateMachine utilityMachine = EntityStateMachine.FindByCustomName(
                    body.gameObject, "Utility");
                TerminusSurvivor.SkillStates.RiftStep rift = utilityMachine
                    ? utilityMachine.state as TerminusSurvivor.SkillStates.RiftStep : null;
                if (rift != null && rift.LocksMovement)
                    frozen = true;
            }
            if (inputBank)
            {
                Vector3 aim = inputBank.aimDirection;
                aim.y = 0f;
                bool hasAim = aim.sqrMagnitude > 0.0001f;
                if (hasAim && direction && !frozen && Util.HasEffectiveAuthority(body.gameObject))
                {
                    // Snap the body root to the camera aim every frame. Do not
                    // rely on moveVector smoothing: attack states can leave it
                    // facing old movement input.
                    direction.forward = aim.normalized;
                }
                UpdateLocomotion(frozen ? Vector3.zero : (hasAim ? aim.normalized : Vector3.forward), frozen);
            }
            UpdateAimLayer();
            int gestureLayer = animator.GetLayerIndex("Gesture, Override");
            bool gestureActive = gestureLayer >= 0 &&
                !animator.GetCurrentAnimatorStateInfo(gestureLayer).IsName("Empty");
            UpdatePelvisLock(gestureActive);
        }

        // During an attack, keep the pelvis on the aim direction so a sideways
        // locomotion clip does not turn the swing away from the crosshair.
        // Pure locomotion is untouched, and no counter rotation is applied.
        void UpdatePelvisLock(bool gestureActive)
        {
            if (!pelvis || !hasPelvisRestPose || !body || !body.modelLocator || !body.modelLocator.modelTransform)
                return;
            pelvisBlend = Mathf.MoveTowards(pelvisBlend, gestureActive ? 1f : 0f, Time.deltaTime * 12f);
            if (pelvisBlend <= 0f)
                return;
            Quaternion desiredWorld = body.modelLocator.modelTransform.rotation * pelvisRestRelative;
            Vector3 desiredForward = desiredWorld * Vector3.forward;
            desiredForward.y = 0f;
            Vector3 currentForward = pelvis.forward;
            currentForward.y = 0f;
            if (desiredForward.sqrMagnitude < 0.0001f || currentForward.sqrMagnitude < 0.0001f)
                return;
            float desiredYaw = Mathf.Atan2(desiredForward.x, desiredForward.z) * Mathf.Rad2Deg;
            float posedYaw = Mathf.Atan2(currentForward.x, currentForward.z) * Mathf.Rad2Deg;
            float correction = Mathf.DeltaAngle(posedYaw, desiredYaw) * pelvisBlend;
            if (Mathf.Abs(correction) < 0.001f)
                return;
            pelvis.rotation = Quaternion.AngleAxis(correction, Vector3.up) * pelvis.rotation;
        }

        void UpdateLocomotion(Vector3 flatForward, bool frozen = false)
        {
            // MoveX/MoveY are written by TerminusMainState, which runs for the
            // body machine every frame and keeps the walk blend alive even when
            // this component is not active. This only tracks strafe input for
            // the Aim layer weight.
            if (frozen || !inputBank)
            {
                smoothedMove = Vector2.zero;
                return;
            }
            Vector3 move = inputBank.moveVector;
            Quaternion facing = Quaternion.LookRotation(flatForward, Vector3.up);
            Vector3 localMove = Quaternion.Inverse(facing) * move;
            localMove.y = 0f;
            float amount = Mathf.Clamp01(localMove.magnitude);
            if (localMove.sqrMagnitude > 0.0001f)
                localMove.Normalize();
            Vector2 target = new Vector2(localMove.x, localMove.z) * amount;
            // Fast exponential blend: quick direction taps settle in about
            // 0.08s instead of lagging through old directions.
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 14f);
            smoothedMove = Vector2.Lerp(smoothedMove, target, blend);
            if (smoothedMove.sqrMagnitude > 1f)
                smoothedMove.Normalize();
        }

        void UpdateAimLayer()
        {
            if (aimLayerIndex < 0)
            {
                aimLayerIndex = animator.GetLayerIndex("Aim");
                if (aimLayerIndex < 0)
                    return;
            }
            int fullBodyLayer = animator.GetLayerIndex("FullBody, Override");
            int gestureLayer = animator.GetLayerIndex("Gesture, Override");
            bool fullBodyActive = fullBodyLayer >= 0 &&
                !animator.GetCurrentAnimatorStateInfo(fullBodyLayer).IsName("Empty");
            bool gestureActive = gestureLayer >= 0 &&
                !animator.GetCurrentAnimatorStateInfo(gestureLayer).IsName("Empty");

            Vector3 aim = inputBank ? inputBank.aimDirection : Vector3.zero;
            float aimLength = aim.magnitude;
            Vector2 targetAim = Vector2.zero;
            if (aimLength > 0.001f)
            {
                float pitch = Mathf.Asin(Mathf.Clamp(aim.y / aimLength, -1f, 1f)) * Mathf.Rad2Deg;
                float blendPitch = Mathf.Abs(pitch) <= AimPitchDeadZone ? 0f :
                    (pitch - Mathf.Sign(pitch) * AimPitchDeadZone) / (AimPitchRange - AimPitchDeadZone);
                targetAim = new Vector2(0f, Mathf.Clamp(blendPitch, -1f, 1f));
            }
            if (!aimInitialized)
            {
                smoothedAim = targetAim;
                aimInitialized = true;
            }
            smoothedAim = Vector2.MoveTowards(smoothedAim, targetAim,
                Time.deltaTime * (gestureActive ? 12f : 4f));
            float targetWeight = aimLength > 0.001f ? 1f : 0f;
            aimWeight = Mathf.MoveTowards(aimWeight, targetWeight, Time.deltaTime * 8f);

            float targetLayerWeight;
            if (fullBodyActive)
                targetLayerWeight = 0f;
            else if (gestureActive)
            {
                // Attack clips own the spine and arms while they play. The Aim
                // layer stays off so the full swing animation can play.
                targetLayerWeight = 0f;
            }
            else
            {
                // Pure strafing uses the authored clips. The neutral Aim pose
                // would pull the torso back toward the strafing hips.
                float strafeAmount = Mathf.Clamp01(Mathf.Abs(smoothedMove.x) * 1.5f);
                targetLayerWeight = aimWeight * (1f - strafeAmount);
            }
            layerBlend = Mathf.MoveTowards(layerBlend, targetLayerWeight, Time.deltaTime * 12f);
            animator.SetFloat("AimX", smoothedAim.x);
            animator.SetFloat("AimY", smoothedAim.y);
            animator.SetFloat("AimWeight", aimWeight);
            animator.SetLayerWeight(aimLayerIndex, layerBlend);
        }

        void RestoreAim()
        {
            if (body && forcedAim)
                body.alwaysAim = originalAlwaysAim;
            forcedAim = false;
        }

        void OnDisable()
        {
            RestoreAim();
        }
    }
}
