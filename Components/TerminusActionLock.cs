using RoR2;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// One exclusive action at a time. Shatterfall may interrupt anything,
    /// and no other skill may start while another one is running.
    /// </summary>
    public class TerminusActionLock : MonoBehaviour
    {
        SkillSlot? active;

        public bool CanStart(SkillSlot slot)
        {
            if (slot == SkillSlot.Utility)
                return active != SkillSlot.Utility;
            if (active == null)
                return true;
            return active == slot;
        }

        public void Begin(SkillSlot slot)
        {
            active = slot;
        }

        public void End(SkillSlot slot)
        {
            if (active == slot)
                active = null;
        }
    }
}
