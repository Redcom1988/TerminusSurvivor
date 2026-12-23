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

        internal static void HealToFraction(HealthComponent health, float fraction)
        {
            if (!health)
                return;
            float target = EffectiveMaxHealth(health) * Mathf.Clamp01(fraction);
            float current = Mathf.Min(health.health, health.fullHealth) + health.shield;
            HealAmount(health, Mathf.Max(0f, target - current));
        }

        internal static void HealFlat(HealthComponent health, float amount)
        {
            HealAmount(health, amount);
        }

        static void HealAmount(HealthComponent health, float amount)
        {
            if (!NetworkServer.active || !health || amount <= 0f)
                return;
            // Abyssal Empowering seals ability healing, including Reanimate.
            CharacterBody healedBody = health.GetComponent<CharacterBody>();
            if (TerminusAbyssalEmpowering.IsEmpowered(healedBody))
                return;
            if (!ShieldAsHealth(health))
            {
                health.Heal(amount, default);
                return;
            }
            float missingHealth = Mathf.Max(0f, health.fullHealth - health.health);
            float healHealth = Mathf.Min(amount, missingHealth);
            if (healHealth > 0f)
                health.Heal(healHealth, default);
            amount -= healHealth;
            if (amount > 0f && health.fullShield > 0f)
                health.RechargeShield(amount);
        }
    }
}
