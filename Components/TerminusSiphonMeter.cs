using RoR2;
using RoR2.Projectile;
using System.Collections.Generic;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Components
{
    /// <summary>
    /// Power Siphon resource. Drains while the funnel is up, refills after a
    /// short delay, and absorbs enemy projectiles in a frontal cone.
    /// </summary>
    public class TerminusSiphonMeter : MonoBehaviour
    {
        public float meter = TerminusTuning.SiphonMax;
        public bool active;

        CharacterBody body;
        HealthComponent healthComponent;
        InputBankTest inputBank;
        TeamComponent teamComponent;
        TerminusCalamityCharge charges;

        float refillDelay;
        float absorbAccumulator;
        float grantTimer;
        int displayedStacks = -1;

        readonly Collider[] buffer = new Collider[64];
        readonly HashSet<ProjectileController> seen = new HashSet<ProjectileController>();

        void Awake()
        {
            body = GetComponent<CharacterBody>();
            healthComponent = GetComponent<HealthComponent>();
            inputBank = GetComponent<InputBankTest>();
            teamComponent = GetComponent<TeamComponent>();
            charges = GetComponent<TerminusCalamityCharge>();
        }

        public float MaxMeter
        {
            get
            {
                float max = TerminusTuning.SiphonMax;
                // Extra Special stocks (Lysate Cell and anything else that adds
                // them) each add 25. This reads the final stock count, so no
                // specific item is named.
                try
                {
                    GenericSkill special = body && body.skillLocator ? body.skillLocator.special : null;
                    if (special)
                    {
                        int extraStocks = Mathf.Max(0, special.maxStock - 1);
                        max += Mathf.Min(extraStocks, 5) * 25f;
                    }
                }
                catch
                {
                }
                return max;
            }
        }

        public bool CanActivate
        {
            get { return meter >= TerminusTuning.SiphonMinToRaise; }
        }

        public void SetActive(bool value)
        {
            if (active == value)
                return;
            active = value;
            if (!value)
                refillDelay = TerminusTuning.SiphonRefillDelay;
        }

        public void AddMeter(float amount)
        {
            if (amount <= 0f)
                return;
            meter = Mathf.Min(MaxMeter, meter + amount);
            SyncBuff();
        }

        /// <summary>Refills the meter, used when Terminus revives.</summary>
        public void RefillFull()
        {
            meter = MaxMeter;
            refillDelay = 0f;
            SyncBuff();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            if (active)
            {
                meter -= TerminusTuning.SiphonDrainPerSecond * dt;
                if (NetworkServer.active)
                    AbsorbProjectiles();
            }
            else
            {
                if (refillDelay > 0f)
                    refillDelay -= dt;
                else
                    meter += TerminusTuning.SiphonRefillPerSecond * dt;
            }

            meter = Mathf.Clamp(meter, 0f, MaxMeter);
            if (active && meter <= 0f)
                active = false;

            if (grantTimer > 0f)
                grantTimer -= dt;

            SyncBuff();
        }

        void AbsorbProjectiles()
        {
            Vector3 origin = transform.position + Vector3.up * 1.5f;
            Vector3 aim = inputBank ? inputBank.aimDirection : transform.forward;
            float minDot = Mathf.Cos(TerminusTuning.SiphonConeHalfAngle * Mathf.Deg2Rad);

            int count = Physics.OverlapSphereNonAlloc(origin, TerminusTuning.SiphonAbsorbRadius,
                buffer, LayerIndex.projectile.mask, QueryTriggerInteraction.Collide);

            seen.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider collider = buffer[i];
                if (!collider)
                    continue;
                ProjectileController projectile = collider.GetComponentInParent<ProjectileController>();
                if (!projectile || !projectile.gameObject || seen.Contains(projectile))
                    continue;
                seen.Add(projectile);

                if (projectile.owner == gameObject)
                    continue;

                TeamFilter filter = projectile.GetComponent<TeamFilter>();
                if (filter && teamComponent && filter.teamIndex == teamComponent.teamIndex)
                    continue;

                Vector3 to = projectile.transform.position - origin;
                if (to.sqrMagnitude < 0.0001f)
                    continue;
                if (Vector3.Dot(to.normalized, aim) < minDot)
                    continue;

                ProjectileDamage damage = projectile.GetComponent<ProjectileDamage>();
                float absorbed = damage ? Mathf.Max(1f, damage.damage) : 10f;

                NetworkServer.Destroy(projectile.gameObject);
                OnAbsorbed(absorbed);
            }
        }

        void OnAbsorbed(float amount)
        {
            absorbAccumulator += amount;
            float threshold = Mathf.Max(1f,
                LevelHealth() * TerminusTuning.SiphonChargeThresholdFraction);

            while (absorbAccumulator >= threshold && grantTimer <= 0f)
            {
                absorbAccumulator -= threshold;
                grantTimer = TerminusTuning.SiphonGrantInterval;
                TerminusSounds.PlaySiphonCharge(transform.position);

                if (charges)
                    charges.AddCharge(1f);
                if (healthComponent && body)
                    healthComponent.AddBarrier(body.maxHealth * TerminusTuning.SiphonBarrierFraction);
            }
        }

        float LevelHealth()
        {
            if (!body)
                return 100f;
            return Mathf.Max(1f, body.baseMaxHealth + body.levelMaxHealth * Mathf.Max(0f, body.level - 1f));
        }

        void SyncBuff()
        {
            if (!NetworkServer.active || !body || TerminusBuffs.Siphon == null)
                return;
            // One stack per percent, drawn as a percentage.
            int stacks = Mathf.Clamp(Mathf.FloorToInt(meter), 0, 100);
            if (stacks == displayedStacks)
                return;
            displayedStacks = stacks;
            body.SetBuffCount(TerminusBuffs.Siphon.buffIndex, stacks);
        }
    }
}
