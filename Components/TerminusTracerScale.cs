using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Scales the tracer width and streak length from the firing body's size.
    /// Width uses mild/sublinear scaling so the tracer does not become huge at
    /// max Seething Rage; length is capped at 1.5x.
    /// </summary>
    public class TerminusTracerScale : MonoBehaviour
    {
        public float baseWidth = 2.4f;
        public float baseLength = 9f;

        void OnEnable()
        {
            ApplyScale();
        }

        void Start()
        {
            ApplyScale();
        }

        void ApplyScale()
        {
            EffectComponent effect = GetComponent<EffectComponent>();
            if (!effect || effect.effectData == null)
                return;
            GameObject rootObject = effect.effectData.rootObject;
            if (!rootObject)
                return;
            CharacterBody body = rootObject.GetComponent<CharacterBody>();
            if (!body)
                return;

            float sizeScale = Mathf.Max(1f, body.currentScale);
            float widthScale = 0.6f + 0.4f * sizeScale;
            float lengthScale = Mathf.Min(1.5f, 0.75f + 0.25f * sizeScale);

            Tracer tracer = GetComponent<Tracer>();
            if (tracer)
                tracer.length = baseLength * lengthScale;

            LineRenderer[] lines = GetComponentsInChildren<LineRenderer>(true);
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i].startWidth = baseWidth * widthScale;
                lines[i].endWidth = baseWidth * widthScale;
            }
        }
    }
}
