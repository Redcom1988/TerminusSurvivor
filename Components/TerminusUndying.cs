using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Undying kill stacks. Kills during a stage give temporary base-health
    /// stacks. At the start of the next stage, half of the stage stacks become
    /// permanent run stacks. State is stored on the CharacterMaster so it
    /// survives the body respawn on every stage change.
    /// </summary>
    public class TerminusUndying : MonoBehaviour
    {
        CharacterBody body;
        TerminusPersistentState state;
        int cachedBuffStacks = -1;

        TerminusPersistentState State
        {
            get
            {
                if (!state && NetworkServer.active)
                    state = TerminusPersistentState.Ensure(body ? body : GetComponent<CharacterBody>());
                return state;
            }
        }

        public int TotalStacks
        {
            get
            {
                if (NetworkServer.active)
                {
                    TerminusPersistentState persistent = State;
                    return persistent ? persistent.UndyingTotalStacks : 0;
                }
                if (body && TerminusBuffs.Undying != null)
                    return body.GetBuffCount(TerminusBuffs.Undying.buffIndex);
                return 0;
            }
        }

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        void Start()
        {
            if (!NetworkServer.active || !body)
                return;
            // New body on a new stage: restore the stacks saved on the master.
            // The stage-key check also covers bodies that start after the
            // global stage-start hook, so the roll cannot be missed.
            if (State)
            {
                State.EnsureStage(TerminusPersistentState.CurrentStageKey());
                SyncBuff();
                body.MarkAllStatsDirty();
                Log.Debug("Talents", $"Undying restored on new body permanent={State.undyingPermanentStacks} " +
                    $"stage={State.undyingStageStacks} total={State.UndyingTotalStacks}");
            }
        }

        public void AddKill(CharacterBody victim)
        {
            if (!NetworkServer.active || !body || !victim)
                return;
            if (!TerminusTalent.Has(body, TerminusTalent.Talent.Undying))
                return;
            TerminusPersistentState persistent = State;
            if (!persistent)
                return;
            int gain = victim.isBoss ? TerminusTuning.UndyingBossKillStacks
                : (victim.isElite ? TerminusTuning.UndyingEliteKillStacks : 1);
            int before = persistent.UndyingTotalStacks;
            persistent.AddUndyingStacks(gain);
            if (persistent.UndyingTotalStacks == before)
                return;
            SyncBuff();
            body.MarkAllStatsDirty();
        }

        public void OnStageStart()
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState persistent = State;
            if (!persistent)
                return;
            // The global stage hook rolls the master once. Only make sure this
            // stage was rolled, then sync the new total; never roll twice.
            persistent.EnsureStage(TerminusPersistentState.CurrentStageKey());
            SyncBuff();
            body.MarkAllStatsDirty();
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Undying == null)
                return;
            TerminusPersistentState persistent = State;
            int total = persistent ? persistent.UndyingTotalStacks : 0;
            body.SetBuffCount(TerminusBuffs.Undying.buffIndex, total);
        }

        void Update()
        {
            if (NetworkServer.active || !body || TerminusBuffs.Undying == null)
                return;
            int stacks = body.GetBuffCount(TerminusBuffs.Undying.buffIndex);
            if (stacks != cachedBuffStacks)
            {
                cachedBuffStacks = stacks;
                body.MarkAllStatsDirty();
            }
        }
    }
}
