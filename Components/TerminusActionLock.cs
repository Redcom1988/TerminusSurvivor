using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// One exclusive action at a time. Shatterfall may interrupt anything, and
    /// Primary can be cancelled into Secondary or Special after a short window.
    /// </summary>
    public class TerminusActionLock : MonoBehaviour
    {
        SkillSlot? active;
        float beginTime;

        public SkillSlot? ActiveSlot
        {
            get { return active; }
        }

        public float ActiveDuration
        {
            get { return active.HasValue ? Time.time - beginTime : 0f; }
        }

        public bool CanStart(SkillSlot slot)
        {
            // Nothing may be used while Reanimate is running.
            TerminusApoptosis apoptosis = GetComponent<TerminusApoptosis>();
            if (apoptosis && apoptosis.IsReanimating)
                return false;
            if (slot == SkillSlot.Utility)
            {
                // Chaining is allowed only with an extra Utility stock.
                if (active == SkillSlot.Utility)
                {
                    SkillLocator locator = GetComponent<SkillLocator>();
                    GenericSkill utility = locator ? locator.utility : null;
                    return utility && utility.stock > 0;
                }
                return true;
            }
            if (active == null || active == slot)
                return true;
            // Keep the axe snappy: Secondary or Special may cancel it early.
            if (active == SkillSlot.Primary && (slot == SkillSlot.Secondary || slot == SkillSlot.Special))
                return ActiveDuration >= TerminusTuning.AxeCancelWindow;
            return false;
        }

        public void Begin(SkillSlot slot)
        {
            active = slot;
            beginTime = Time.time;
        }

        public void End(SkillSlot slot)
        {
            if (active == slot)
                active = null;
        }

        /// <summary>Stops the running axe once the cancel window has passed.</summary>
        public static void TryCancelPrimary(GameObject owner)
        {
            TerminusActionLock actionLock = owner ? owner.GetComponent<TerminusActionLock>() : null;
            if (!actionLock || actionLock.active != SkillSlot.Primary ||
                actionLock.ActiveDuration < TerminusTuning.AxeCancelWindow)
                return;
            EntityStateMachine weapon = EntityStateMachine.FindByCustomName(owner, "Weapon");
            if (weapon && weapon.state is TerminusSurvivor.SkillStates.MassacreAxe)
            {
                weapon.SetNextStateToMain();
                Log.Debug("Abilities", $"Primary cancelled after {actionLock.ActiveDuration:0.##}s.");
            }
        }
    }
}
