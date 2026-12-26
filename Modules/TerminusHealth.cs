using RoR2;
using TerminusSurvivor.Components;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Modules
{
    /// <summary>
    /// Health-fraction helper. Transcendence leaves max health at 1 and moves
    /// the rest of the pool into shields, so plain maxHealth fractions would
    /// make every heal worthless. When almost all health is shield, treat
    /// health + shield as the effective pool and restore shield after health.
    /// </summary>
    internal static class TerminusHealth
    {
        static bool ShieldAsHealth(HealthComponent health)
        {
            return health && health.fullHealth <= 1.5f && health.fullShield > health.fullHealth;
        }

        internal static float EffectiveMaxHealth(HealthComponent health)
        {
            if (!health)
                return 1f;
            float pool = ShieldAsHealth(health)
                ? health.fullHealth + health.fullShield
                : health.fullHealth;
            return Mathf.Max(1f, pool);
        }

        internal static void HealFraction(HealthComponent health, float fraction)
        {
            if (!health || fraction <= 0f)
                return;
            HealAmount(health, EffectiveMaxHealth(health) * fraction);
        }

        internal static void HealToFraction(HealthComponent health, float fraction,
            bool ignoreHealingReduction = false)
        {
            if (!health)
                return;
            float target = EffectiveMaxHealth(health) * Mathf.Clamp01(fraction);
            float current = Mathf.Min(health.health, health.fullHealth) + health.shield;
            HealAmount(health, Mathf.Max(0f, target - current), ignoreHealingReduction);
        }

        internal static void HealFlat(HealthComponent health, float amount)
        {
            HealAmount(health, amount);
        }

        static void HealAmount(HealthComponent health, float amount,
            bool ignoreHealingReduction = false)
        {
            if (!NetworkServer.active || !health || amount <= 0f)
                return;
            // Abyssal Empowering seals ability healing, including Reanimate.
            CharacterBody healedBody = health.GetComponent<CharacterBody>();
            if (TerminusAbyssalEmpowering.IsEmpowered(healedBody))
                return;
            ProcChainMask procChainMask = default(ProcChainMask);
            if (ignoreHealingReduction)
            {
                // ProcType.BypassHealingMultipliers = 2. The compile-time RoR2
                // reference lacks this newer enum member, so cast by value.
                procChainMask.AddProc((ProcType)2);
            }
            // Reanimate must restore its flat fraction even when the
            // HealingDisabled buff would normally reject all healing.
            if (ignoreHealingReduction && healedBody &&
                healedBody.HasBuff(RoR2Content.Buffs.HealingDisabled))
            {
                RestoreDirect(health, amount);
                return;
            }
            if (!ShieldAsHealth(health))
            {
                health.Heal(amount, procChainMask, true);
                return;
            }
            float missingHealth = Mathf.Max(0f, health.fullHealth - health.health);
            float healHealth = Mathf.Min(amount, missingHealth);
            if (healHealth > 0f)
                health.Heal(healHealth, procChainMask, true);
            amount -= healHealth;
            if (amount > 0f && health.fullShield > 0f)
                health.RechargeShield(amount);
        }

        // Server-only fallback that ignores HealingDisabled and heal multipliers.
        static void RestoreDirect(HealthComponent health, float amount)
        {
            float missingHealth = Mathf.Max(0f, health.fullHealth - health.health);
            float healHealth = Mathf.Min(amount, missingHealth);
            if (healHealth > 0f)
                health.Networkhealth = health.health + healHealth;
            amount -= healHealth;
            if (amount > 0f && health.fullShield > 0f)
                health.Networkshield = Mathf.Min(health.fullShield, health.shield + amount);
            CharacterBody body = health.GetComponent<CharacterBody>();
            if (body)
                body.MarkAllStatsDirty();
        }
    }
}
