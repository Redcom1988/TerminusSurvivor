using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Debug view of the real Siphon absorb area: a solid yellow sphere of
    /// SiphonAbsorbRadius * sizeScale centred above the body, plus the forward
    /// cone of SiphonConeHalfAngle around aimDirection.
    /// </summary>
    public class TerminusSiphonDebugOverlay : MonoBehaviour
    {
        CharacterBody body;
        InputBankTest inputBank;
        GameObject sphere;
        LineRenderer aimLine;
        LineRenderer[] coneRays = new LineRenderer[4];
        Material sphereMaterial;
        Material lineMaterial;

        public static TerminusSiphonDebugOverlay Create(CharacterBody body)
        {
            if (!body)
                return null;
            GameObject holder = new GameObject("TerminusSiphonDebug");
            TerminusSiphonDebugOverlay overlay = holder.AddComponent<TerminusSiphonDebugOverlay>();
            overlay.body = body;
            overlay.inputBank = body.GetComponent<InputBankTest>();
            return overlay;
        }

        void Start()
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (!shader)
                return;

            sphereMaterial = new Material(shader);
            sphereMaterial.SetColor("_Color", new Color(1f, 0.88f, 0f, 0.45f));
            sphereMaterial.renderQueue = 3100;

            lineMaterial = new Material(shader);
            lineMaterial.renderQueue = 3101;

            sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "SiphonDebugSphere";
            Collider sphereCollider = sphere.GetComponent<Collider>();
            if (sphereCollider)
                Destroy(sphereCollider);
            MeshRenderer sphereRenderer = sphere.GetComponent<MeshRenderer>();
            sphereRenderer.sharedMaterial = sphereMaterial;
            sphereRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sphereRenderer.receiveShadows = false;

            aimLine = CreateLine(2, new Color(1f, 0.88f, 0f, 1f));
            for (int i = 0; i < coneRays.Length; i++)
                coneRays[i] = CreateLine(2, new Color(1f, 0.5f, 0f, 1f));
            UpdateOverlay();
        }

        LineRenderer CreateLine(int points, Color color)
        {
            GameObject child = new GameObject("line");
            child.transform.SetParent(transform, false);
            LineRenderer line = child.AddComponent<LineRenderer>();
            line.material = lineMaterial;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.startWidth = 0.14f;
            line.endWidth = 0.14f;
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        void LateUpdate()
        {
            UpdateOverlay();
        }

        void UpdateOverlay()
        {
            if (!body)
                return;
            float sizeScale = Mathf.Max(1f, body.currentScale);
            Transform bodyTransform = body.gameObject.transform;
            Vector3 center = bodyTransform.position + Vector3.up * (1.5f * sizeScale);
            float radius = TerminusTuning.SiphonAbsorbRadius * sizeScale;
            Vector3 aim = inputBank ? inputBank.aimDirection : bodyTransform.forward;
            if (aim.sqrMagnitude < 0.0001f)
                aim = bodyTransform.forward;
            aim.Normalize();

            if (sphere)
            {
                sphere.transform.position = center;
                sphere.transform.localScale = Vector3.one * (radius * 2f);
            }
            if (aimLine)
                aimLine.SetPositions(new[] { center, center + aim * radius });

            Vector3 right = Vector3.Cross(Vector3.up, aim);
            if (right.sqrMagnitude < 0.001f)
                right = Vector3.Cross(Vector3.forward, aim);
            right.Normalize();
            Vector3 up = Vector3.Cross(aim, right).normalized;
            float halfAngle = TerminusTuning.SiphonConeHalfAngle;
            Vector3[] rayDirections =
            {
                Quaternion.AngleAxis(halfAngle, up) * aim,
                Quaternion.AngleAxis(-halfAngle, up) * aim,
                Quaternion.AngleAxis(halfAngle, right) * aim,
                Quaternion.AngleAxis(-halfAngle, right) * aim
            };
            for (int i = 0; i < coneRays.Length; i++)
            {
                if (coneRays[i])
                    coneRays[i].SetPositions(new[]
                    {
                        center, center + rayDirections[i] * radius
                    });
            }
        }

        void OnDestroy()
        {
            if (sphere)
                Destroy(sphere);
            if (sphereMaterial)
                Destroy(sphereMaterial);
            if (lineMaterial)
                Destroy(lineMaterial);
        }
    }
}
