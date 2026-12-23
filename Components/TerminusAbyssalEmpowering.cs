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
        float auraTimer;

        void Awake()
        {
            body = GetComponent<CharacterBody>();
        }

        // Local visual aura on every machine. The buff itself is networked.
        void Update()
        {
            if (!body || !IsEmpowered(body) || !TerminusEffects.AbyssalAura)
                return;
            auraTimer -= Time.deltaTime;
            if (auraTimer > 0f)
                return;
            auraTimer = 0.7f;
            Transform parent = body.modelLocator && body.modelLocator.modelTransform
                ? body.modelLocator.modelTransform : body.gameObject.transform;
            if (!parent)
                return;
            float scale = Mathf.Max(1f, body.currentScale) * 1.15f;
            GameObject layer = TerminusEffects.SpawnAttached(TerminusEffects.AbyssalAura,
                parent, Vector3.zero, Quaternion.identity, scale);
            if (layer)
                Destroy(layer, 1.8f);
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

        /// <summary>Empowered Secondary hits burst into an abyssal blast.</summary>
        public static void BurstSecondary(CharacterBody owner, Vector3 position)
        {
            if (!NetworkServer.active || !owner || !IsEmpowered(owner))
                return;
            float sizeScale = TerminusSeethingRage.RangeScaleFactor(owner);
            float radius = TerminusTuning.AbyssalSecondaryBurstRadius * sizeScale;
            TeamIndex team = owner.teamComponent ? owner.teamComponent.teamIndex : TeamIndex.Player;
            new BlastAttack
            {
                attacker = owner.gameObject,
                inflictor = owner.gameObject,
                baseDamage = owner.damage * TerminusTuning.AbyssalSecondaryBurstDamageCoefficient,
                baseForce = 0f,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.AbyssalSecondaryBurstProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Secondary),
                crit = false
            }.Fire();
            TerminusSeethingRage rage = owner.GetComponent<TerminusSeethingRage>();
            GameObject effect = TerminusEffects.BlastExplosionFor(owner,
                rage && rage.RageBonus > 0f);
            TerminusEffects.Spawn(effect, position, Quaternion.identity,
                Mathf.Max(1f, radius / (4f * TerminusSeethingRage.BaseSizeMultiplier)));
            TerminusEffects.SpawnShake(position, 0.4f, 0.15f, 30f);
        }
    }
}
