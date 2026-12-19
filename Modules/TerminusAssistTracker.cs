using RoR2;
using System.Collections.Generic;
using TerminusSurvivor.Components;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Remembers which Terminus bodies recently damaged an enemy. If another
    /// player or the environment gets the killing blow, those Terminus bodies
    /// still receive Apoptosis for the assist.
    /// </summary>
    internal static class TerminusAssistTracker
    {
        class Credit
        {
            public CharacterBody body;
            public float lastTime;
        }

        static readonly Dictionary<HealthComponent, List<Credit>> credits =
            new Dictionary<HealthComponent, List<Credit>>();
        static float lastCleanup;

        internal static void Record(CharacterBody attacker, CharacterBody victim, float damageDealt)
        {
            if (!NetworkServer.active || !attacker || !victim || attacker == victim || damageDealt <= 0f)
                return;
            if (!attacker.healthComponent || !attacker.healthComponent.alive)
                return;
            HealthComponent victimHealth = victim.healthComponent;
            if (!victimHealth || !victimHealth.alive)
                return;
            if (!attacker.GetComponent<TerminusApoptosis>())
                return;
            if (attacker.teamComponent && victim.teamComponent &&
                attacker.teamComponent.teamIndex == victim.teamComponent.teamIndex)
                return;
            float now = Time.time;
            if (!credits.TryGetValue(victimHealth, out List<Credit> list))
            {
                list = new List<Credit>();
                credits[victimHealth] = list;
            }
            float window = Mathf.Max(0.1f, TerminusTuning.ApoptosisAssistWindow);
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (!list[i].body || now - list[i].lastTime > window)
                    list.RemoveAt(i);
            }
            Credit found = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].body == attacker)
                {
                    found = list[i];
                    break;
                }
            }
            if (found == null)
            {
                found = new Credit { body = attacker };
                list.Add(found);
            }
            found.lastTime = now;

            if (now - lastCleanup >= 5f)
            {
                lastCleanup = now;
                Cleanup(now, window);
            }
        }

        static void Cleanup(float now, float window)
        {
            List<HealthComponent> remove = null;
            foreach (KeyValuePair<HealthComponent, List<Credit>> pair in credits)
            {
                bool any = false;
                List<Credit> list = pair.Value;
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (!list[i].body || now - list[i].lastTime > window)
                        list.RemoveAt(i);
                }
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i].body)
                    {
                        any = true;
                        break;
                    }
                }
                if (!pair.Key || !any)
                {
                    if (remove == null)
                        remove = new List<HealthComponent>();
                    remove.Add(pair.Key);
                }
            }
            if (remove != null)
            {
                for (int i = 0; i < remove.Count; i++)
                    credits.Remove(remove[i]);
            }
        }

        internal static void Clear()
        {
            credits.Clear();
            lastCleanup = 0f;
        }

        internal static List<CharacterBody> TakeAssists(CharacterBody victim, CharacterBody killer)
        {
            List<CharacterBody> result = new List<CharacterBody>();
            if (!NetworkServer.active || !victim || !victim.healthComponent)
                return result;
            HealthComponent victimHealth = victim.healthComponent;
            if (!credits.TryGetValue(victimHealth, out List<Credit> list))
                return result;
            credits.Remove(victimHealth);
            float now = Time.time;
            float window = Mathf.Max(0.1f, TerminusTuning.ApoptosisAssistWindow);
            for (int i = 0; i < list.Count; i++)
            {
                CharacterBody body = list[i].body;
                if (!body || body == victim || body == killer || now - list[i].lastTime > window)
                    continue;
                if (!result.Contains(body))
                    result.Add(body);
            }
            return result;
        }
    }
}
