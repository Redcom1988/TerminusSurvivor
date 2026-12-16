using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Keeps the body facing the crosshair while moving sideways. The Terminus
    /// animation clips already angle hips and legs toward the movement direction
    /// while the chest and head face forward, so the pelvis must not be rotated
    /// back. Forcing the pelvis forward erased the strafe poses and twisted the
    /// Shatterfall clips.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class TerminusCameraFacing : MonoBehaviour
    {
        CharacterBody body;
        bool originalAlwaysAim;
        bool forcedAim;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            originalAlwaysAim = body && body.alwaysAim;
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

        void OnDisable()
        {
            RestoreAim();
        }
    }
}
