using RoR2;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Abyssal Empowering state, kept on the master so it survives stage body
    /// respawns. A ritual starts it at full Abyssal Energy and another ritual
    /// stops it. While active, Terminus cannot heal from his own abilities.
    /// </summary>
    public class TerminusAbyssalEmpowering : MonoBehaviour
    {
        CharacterBody body;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        void Start()
        {
            if (!NetworkServer.active || !body || !TerminusBuffs.AbyssalEmpowering)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(body);
            if (state && state.abyssalEmpowering)
                body.AddBuff(TerminusBuffs.AbyssalEmpowering);
        }

        public static bool IsEmpowered(CharacterBody target)
        {
            return target && TerminusBuffs.AbyssalEmpowering &&
                target.HasBuff(TerminusBuffs.AbyssalEmpowering);
        }

        public static void SetEmpowered(CharacterBody target, bool value)
        {
            if (!NetworkServer.active || !target || !TerminusBuffs.AbyssalEmpowering)
                return;
            TerminusPersistentState state = TerminusPersistentState.Ensure(target);
            if (state)
                state.abyssalEmpowering = value;
            if (value)
                target.AddBuff(TerminusBuffs.AbyssalEmpowering);
            else
                target.RemoveBuff(TerminusBuffs.AbyssalEmpowering);
            target.MarkAllStatsDirty();
            Log.Debug("Abilities", $"Abyssal Empowering={(value ? "on" : "off")}");
        }

        /// <summary>Empowered Secondary hits pull nearby enemies to the hit point.</summary>
        public static void PullEnemiesToward(CharacterBody owner, Vector3 position)
        {
            if (!NetworkServer.active || !owner || !IsEmpowered(owner))
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(owner);
            float radius = TerminusTuning.AbyssalSecondaryPullRadius * sizeScale;
            TeamIndex team = owner.teamComponent ? owner.teamComponent.teamIndex : TeamIndex.Player;
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive || health == owner.healthComponent ||
                    seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                CharacterMotor motor = health.body.characterMotor;
                if (!motor)
                    continue;
                Vector3 pull = position - health.body.corePosition;
                if (pull.sqrMagnitude < 0.01f)
                    continue;
                motor.ApplyForce(pull.normalized *
                    TerminusTuning.AbyssalSecondaryPullForce, true, false);
            }
        }
    }
}
