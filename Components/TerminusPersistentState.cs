using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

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
        public float abyssalEnergy = TerminusTuning.SiphonMaxPoints;
        public float abyssalOvercharge;
        public int undyingPermanentStacks;
        public int undyingStageStacks;
        public bool abyssalEmpowering;
        public int abyssalRitualOverchargePercent;
        // Guards the stage-start roll so it runs once per stage even when
        // bodies spawn before or after Stage.onStageStartGlobal.
        string lastStageKey = string.Empty;

        public static string CurrentStageKey()
        {
            string scene = SceneManager.GetActiveScene().name;
            int clearCount = Run.instance ? Run.instance.stageClearCount : -1;
            return scene + ":" + clearCount;
        }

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
            int stageBefore = undyingStageStacks;
            int keep = Mathf.FloorToInt(undyingStageStacks *
                Mathf.Clamp01(TerminusTuning.UndyingStageStackKeepFraction));
            undyingPermanentStacks = Mathf.Min(TerminusTuning.UndyingHealthStackCap,
                undyingPermanentStacks + keep);
            undyingStageStacks = 0;
            Log.Debug("Talents", $"Undying stage roll stage={stageBefore} keep={keep} " +
                $"permanent={undyingPermanentStacks} total={UndyingTotalStacks}");
        }

        /// <summary>Stage-start reset: roll Undying stacks once per stage and clear the per-stage Reanimate penalty.</summary>
        public bool BeginStage(string stageKey)
        {
            if (!NetworkServer.active)
                return false;
            if (string.IsNullOrEmpty(stageKey))
                stageKey = CurrentStageKey();
            if (stageKey == lastStageKey)
                return false;
            lastStageKey = stageKey;
            RollStageStacks();
            reanimateTriggersThisStage = 0;
            return true;
        }

        /// <summary>Fallback for bodies that spawn after Stage.onStageStartGlobal.</summary>
        public void EnsureStage(string stageKey)
        {
            if (!NetworkServer.active)
                return;
            if (string.IsNullOrEmpty(stageKey))
                stageKey = CurrentStageKey();
            if (stageKey != lastStageKey)
                BeginStage(stageKey);
        }
    }
}
