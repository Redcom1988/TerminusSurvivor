using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// One exclusive action at a time. Shatterfall may interrupt anything.
    /// Primary can be cancelled into Secondary or Special only late in its
    /// swing, and a cancelled swing resets the axe combo.
    /// </summary>
    public class TerminusActionLock : MonoBehaviour
    {
        SkillSlot? active;
        float beginTime;
        float cancelReadyTime;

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
            // Nothing may be used while Reanimate is running or Abyssal Ritual
            // is channeling.
            TerminusApoptosis apoptosis = GetComponent<TerminusApoptosis>();
            if (apoptosis && apoptosis.IsReanimating)
                return false;
            EntityStateMachine special = EntityStateMachine.FindByCustomName(gameObject, "Special");
            TerminusSurvivor.SkillStates.AbyssalRitual ritual = special
                ? special.state as TerminusSurvivor.SkillStates.AbyssalRitual : null;
            if (ritual != null && ritual.IsChanneling)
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
            // Primary only allows cancelling late in the swing.
            if (active == SkillSlot.Primary && (slot == SkillSlot.Secondary || slot == SkillSlot.Special))
                return Time.time >= cancelReadyTime;
            return false;
        }

        public void Begin(SkillSlot slot, float cancelDelay = 0f)
        {
            active = slot;
            beginTime = Time.time;
            cancelReadyTime = beginTime + Mathf.Max(0f, cancelDelay);
        }

        public void End(SkillSlot slot)
        {
            if (active == slot)
                active = null;
        }

        /// <summary>Clears the action lock when Reanimate interrupts all skills.</summary>
        public void CancelAll()
        {
            active = null;
        }

        /// <summary>Stops the running axe once the cancel window has passed.</summary>
        public static void TryCancelPrimary(GameObject owner)
        {
            TerminusActionLock actionLock = owner ? owner.GetComponent<TerminusActionLock>() : null;
            if (!actionLock || actionLock.active != SkillSlot.Primary ||
                Time.time < actionLock.cancelReadyTime)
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
