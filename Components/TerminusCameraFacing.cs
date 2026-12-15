using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Keeps the body facing the crosshair while moving sideways. Follows
    /// DrogozSurvivor's DrogozCameraFacing: set alwaysAim, then undo any yaw
    /// authored into the locomotion animation on the pelvis.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TerminusCameraFacing : MonoBehaviour
    {
        CharacterBody body;
        ModelLocator locator;
        Animator animator;
        Transform pelvis;
        Quaternion pelvisRestRelative;
        bool hasPelvisRestPose;
        bool originalAlwaysAim;
        bool forcedAim;
        float pelvisCorrectionWeight;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            locator = GetComponent<ModelLocator>();
            originalAlwaysAim = body && body.alwaysAim;
            CacheModel();
        }

        void CacheModel()
        {
            if (!locator || !locator.modelTransform)
                return;
            // The Commando placeholder also has a disabled Animator on
            // modelTransform, which GetComponentInChildren would return first.
            // Always use the real Terminus animator from TerminusModelAnimator.
            animator = TerminusModelAnimator.Get(body);
            pelvis = animator ? FindTransform(animator.transform, "pelvis") : null;
            if (pelvis)
                CachePelvisRestPose();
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

        void RestoreAim()
        {
            if (body && forcedAim)
                body.alwaysAim = originalAlwaysAim;
            forcedAim = false;
        }

        void LateUpdate()
        {
            if (!body || !body.healthComponent || !body.healthComponent.alive ||
                !Util.HasEffectiveAuthority(body.gameObject))
                return;
            if (!animator || !pelvis)
            {
                CacheModel();
                if (!animator || !pelvis)
                    return;
            }
            CorrectPelvisYaw();
        }

        void OnDisable()
        {
            RestoreAim();
        }

        void CachePelvisRestPose()
        {
            if (!pelvis || !locator || !locator.modelTransform)
                return;

            SkinnedMeshRenderer[] renderers =
                locator.modelTransform.GetComponentsInChildren<SkinnedMeshRenderer>(true);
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
                    pelvisRestRelative = Quaternion.Inverse(locator.modelTransform.rotation) *
                        bindWorld.rotation;
                    hasPelvisRestPose = true;
                    return;
                }
            }

            pelvisRestRelative = Quaternion.Inverse(locator.modelTransform.rotation) * pelvis.rotation;
            hasPelvisRestPose = true;
        }

        void CorrectPelvisYaw()
        {
            if (!animator || !animator.enabled || !pelvis || !hasPelvisRestPose)
                return;

            // Only correct the base locomotion layer. Gesture and ability layers
            // own the upper body, but the pelvis stays on layer 0.
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            bool skip = state.IsName("Empty");
            float targetWeight = skip ? 0f : 1f;
            pelvisCorrectionWeight = Mathf.MoveTowards(pelvisCorrectionWeight, targetWeight,
                Time.deltaTime * 8f);
            if (pelvisCorrectionWeight <= 0f)
                return;

            Quaternion desiredWorld = locator.modelTransform.rotation * pelvisRestRelative;
            Vector3 desiredForward = desiredWorld * Vector3.forward;
            desiredForward.y = 0f;
            Vector3 currentForward = pelvis.forward;
            currentForward.y = 0f;
            if (desiredForward.sqrMagnitude < 0.0001f || currentForward.sqrMagnitude < 0.0001f)
                return;

            float desiredYaw = Mathf.Atan2(desiredForward.x, desiredForward.z) * Mathf.Rad2Deg;
            float posedYaw = Mathf.Atan2(currentForward.x, currentForward.z) * Mathf.Rad2Deg;
            float correction = Mathf.DeltaAngle(posedYaw, desiredYaw) * pelvisCorrectionWeight;
            if (Mathf.Abs(correction) < 0.001f)
                return;

            pelvis.rotation = Quaternion.AngleAxis(correction, Vector3.up) * pelvis.rotation;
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
    }
}
