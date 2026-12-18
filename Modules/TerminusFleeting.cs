using RoR2;
using System.Collections.Generic;
using TerminusSurvivor.Components;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Grounding: drags enemies in a tall area toward the ground for a few
    /// seconds, like Paladin's Torpor grounding. The area is taller than it is
    /// wide so high flyers are caught.
    /// </summary>
    internal static class TerminusFleeting
    {
        internal static void Apply(CharacterBody source, float radius, float sizeScale = 1f)
        {
            if (!NetworkServer.active || !source)
                return;

            Vector3 origin = source.transform.position;
            float reach = TerminusTuning.FleetingHeight * Mathf.Max(0.01f, sizeScale);
            Vector3 bottom = origin + Vector3.up * (TerminusTuning.FleetingBottomOffset * Mathf.Max(0.01f, sizeScale));
            Vector3 top = origin + Vector3.up * reach;
            Collider[] overlaps = Physics.OverlapCapsule(bottom, top, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            HashSet<CharacterBody> bodies = new HashSet<CharacterBody>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                CharacterBody body = hurtBox && hurtBox.healthComponent ? hurtBox.healthComponent.body : null;
                if (!body || body == source || bodies.Contains(body))
                    continue;
                if (body.teamComponent && source.teamComponent &&
                    body.teamComponent.teamIndex == source.teamComponent.teamIndex)
                    continue;
                if (body.healthComponent && !body.healthComponent.alive)
                    continue;
                bodies.Add(body);

                if (TerminusBuffs.FleetingDebuff)
                    body.AddTimedBuff(TerminusBuffs.FleetingDebuff.buffIndex, TerminusTuning.GroundingDuration);
                TerminusGroundingController grounding = body.GetComponent<TerminusGroundingController>();
                if (!grounding)
                    grounding = body.gameObject.AddComponent<TerminusGroundingController>();
                grounding.remaining = TerminusTuning.GroundingDuration;
            }
        }
    }
}
