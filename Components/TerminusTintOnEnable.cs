using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Re-applies the variant tint when a cloned effect actually spawns.
    /// Prefab-time edits alone did not reach the rendered LineRenderer colour.
    /// </summary>
    public class TerminusTintOnEnable : MonoBehaviour
    {
        public Color tint = Color.white;
        public bool replaceCloudRemap;

        void OnEnable()
        {
            TerminusEffects.ApplyTintToInstance(gameObject, tint, replaceCloudRemap);
        }
    }
}
