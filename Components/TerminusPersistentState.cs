using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Per-run Terminus state stored on the CharacterMaster. The body is
    /// destroyed and respawned on every stage change, so fields on body
    /// components cannot carry Apoptosis or Undying stacks between stages.
    /// This component lives on the DontDestroyOnLoad master instead.
    /// </summary>
    public class TerminusPersistentState : MonoBehaviour
    {
        public float apoptosis;
        public int reanimateTriggersThisStage;
        public float calamityProgress;
        public float siphonMeter = TerminusTuning.SiphonMaxPoints;
        public int undyingPermanentStacks;
        public int undyingStageStacks;

        public static TerminusPersistentState Ensure(CharacterBody body)
        {
            if (!body || !body.master)
                return null;
            GameObject masterObject = body.master.gameObject;
            TerminusPersistentState state = masterObject.GetComponent<TerminusPersistentState>();
            if (!state)
                state = masterObject.AddComponent<TerminusPersistentState>();
            return state;
        }

        public static TerminusPersistentState Find(CharacterBody body)
        {
            if (!body || !body.master)
                return null;
            return body.master.GetComponent<TerminusPersistentState>();
        }

        public int UndyingTotalStacks
        {
            get
            {
                return Mathf.Clamp(undyingPermanentStacks + undyingStageStacks, 0,
                    TerminusTuning.UndyingHealthStackCap);
            }
        }

        public void AddUndyingStacks(int amount)
        {
            if (!NetworkServer.active || amount <= 0)
                return;
            int room = Mathf.Max(0, TerminusTuning.UndyingHealthStackCap -
                undyingPermanentStacks - undyingStageStacks);
            if (room <= 0)
                return;
            undyingStageStacks += Mathf.Min(room, amount);
        }

        /// <summary>At the next stage, part of the stage stacks become permanent run stacks.</summary>
        public void RollStageStacks()
        {
            if (!NetworkServer.active)
                return;
            int keep = Mathf.FloorToInt(undyingStageStacks *
                Mathf.Clamp01(TerminusTuning.UndyingStageStackKeepFraction));
            undyingPermanentStacks = Mathf.Min(TerminusTuning.UndyingHealthStackCap,
                undyingPermanentStacks + keep);
            undyingStageStacks = 0;
        }

        /// <summary>Stage-start reset: roll Undying stacks and clear the per-stage Reanimate penalty.</summary>
        public void BeginStage()
        {
            if (!NetworkServer.active)
                return;
            RollStageStacks();
            reanimateTriggersThisStage = 0;
        }
    }
}
