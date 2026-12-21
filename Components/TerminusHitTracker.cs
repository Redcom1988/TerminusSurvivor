using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Small per-body hit window tracker for server-side damage-type effects.
    /// </summary>
    public class TerminusHitTracker : MonoBehaviour
    {
        public float lastAxeHitTime = -10f;
        public int axeHits;
        public float lastBlastEffectTime = -10f;
        public float lastParryChargeTime = -10f;
        public float parryChargeUsed;
    }
}
