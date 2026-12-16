using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Undying kill stacks. Kills during a stage give temporary max health
    /// stacks. At the start of the next stage, half of the stage stacks become
    /// permanent run stacks. Stacks persist through Reanimate.
    /// </summary>
    public class TerminusUndying : MonoBehaviour
    {
        CharacterBody body;
        int permanentStacks;
        int stageStacks;
        int cachedBuffStacks = -1;

        public int TotalStacks
        {
            get
            {
                if (NetworkServer.active)
                    return permanentStacks + stageStacks;
                if (body && TerminusBuffs.Undying != null)
                    return body.GetBuffCount(TerminusBuffs.Undying.buffIndex);
                return 0;
            }
        }

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        public void AddKill(CharacterBody victim)
        {
            if (!NetworkServer.active || !body || !victim)
                return;
            if (!TerminusTalent.Has(body, TerminusTalent.Talent.Undying))
                return;
            int gain = victim.isBoss ? TerminusTuning.UndyingBossKillStacks
                : (victim.isElite ? TerminusTuning.UndyingEliteKillStacks : 1);
            int room = Mathf.Max(0, TerminusTuning.UndyingHealthStackCap - permanentStacks - stageStacks);
            if (room <= 0)
                return;
            stageStacks += Mathf.Min(room, gain);
            SyncBuff();
            body.MarkAllStatsDirty();
        }

        public void OnStageStart()
        {
            if (!NetworkServer.active || !body)
                return;
            int keep = Mathf.FloorToInt(stageStacks *
                Mathf.Clamp01(TerminusTuning.UndyingStageStackKeepFraction));
            permanentStacks = Mathf.Min(TerminusTuning.UndyingHealthStackCap, permanentStacks + keep);
            stageStacks = 0;
            SyncBuff();
            body.MarkAllStatsDirty();
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Undying == null)
                return;
            int total = Mathf.Clamp(permanentStacks + stageStacks, 0,
                TerminusTuning.UndyingHealthStackCap);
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
