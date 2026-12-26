using R2API;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using RoR2.CharacterAI;
using RoR2.Projectile;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Modules
{
    internal static class TerminusHooks
    {
        static bool hooked;

        internal static void Init()
        {
            if (hooked)
                return;

            On.RoR2.HealthComponent.TakeDamage += OnTakeDamage;
            On.RoR2.SetStateOnHurt.SetStun += OnSetStun;
#pragma warning disable CS0618 // Global death event still carries the full DamageReport.
            GlobalEventManager.onCharacterDeathGlobal += OnCharacterDeath;
#pragma warning restore CS0618
            Stage.onStageStartGlobal += OnStageStart;
            RecalculateStatsAPI.GetStatCoefficients += GetStatCoefficients;
            // Postfix: runs after the game's own recalculation, so its
            // desiredScale-from-items computation cannot override our size.
            On.RoR2.CharacterBody.RecalculateStats += OnRecalculateStats;
            On.RoR2.UI.HUD.Awake += OnHudAwake;
            On.RoR2.CharacterAI.BaseAI.ManagedFixedUpdate += OnBaseAIManagedFixedUpdate;
            On.RoR2.InteractionDriver.FindBestInteractableObject += OnFindBestInteractableObject;

            hooked = true;
        }

        // Vanilla Taunted only sets customTarget. Copy that target into
        // currentEnemy so taunted enemies actually attack the source, the same
        // fix as TauntAggroFix.
        static void OnBaseAIManagedFixedUpdate(On.RoR2.CharacterAI.BaseAI.orig_ManagedFixedUpdate orig,
            BaseAI self, float deltaTime)
        {
            orig(self, deltaTime);
            if (!NetworkServer.active || !self || !self.body)
                return;
            if (!DLC3Content.Buffs.Taunted || !self.body.HasBuff(DLC3Content.Buffs.Taunted))
                return;
            GameObject target = self.customTarget != null ? self.customTarget.gameObject : null;
            if (!target || target == self.body.gameObject)
                return;
            ProjectileController projectile = target.GetComponent<ProjectileController>();
            if (projectile && projectile.owner)
                target = projectile.owner;
            TeamComponent targetTeam = target.GetComponent<TeamComponent>();
            TeamComponent bodyTeam = self.body.teamComponent;
            if (!targetTeam || !bodyTeam)
                return;
            if (targetTeam.teamIndex == bodyTeam.teamIndex || targetTeam.teamIndex == TeamIndex.Neutral)
                return;
            if (self.currentEnemy.gameObject != target)
                self.currentEnemy.gameObject = target;
            self.enemyAttention = self.enemyAttentionDuration;
        }

        // Seething Rage moves the aim origin up with the enlarged model. The
        // vanilla interaction overlap sphere stays at that high aim origin, so
        // ground pickups and low interactables fall outside it when the body is
        // large. Keep the vanilla result, then fall back to a ground-level
        // overlap scaled with the body.
        static GameObject OnFindBestInteractableObject(
            On.RoR2.InteractionDriver.orig_FindBestInteractableObject orig,
            InteractionDriver self)
        {
            GameObject result = orig(self);
            if (result || !self)
                return result;
            CharacterBody body = self.GetComponent<CharacterBody>();
            if (!body || body.currentScale <= 1.05f ||
                !TerminusTalent.Has(body, TerminusTalent.Talent.SeethingRage))
                return result;
            Interactor interactor = self.GetComponent<Interactor>();
            InputBankTest input = self.GetComponent<InputBankTest>();
            if (!interactor || !input)
                return result;
            Vector3 center = body.footPosition + Vector3.up * 1.2f;
            float radius = Mathf.Max(2.5f, interactor.maxInteractionDistance) *
                Mathf.Max(1f, body.currentScale);
            return interactor.FindBestInteractableObject(
                new Ray(center, input.aimDirection), 0f, center, radius);
        }

        static void OnTakeDamage(On.RoR2.HealthComponent.orig_TakeDamage orig,
            HealthComponent self, DamageInfo damageInfo)
        {
            if (self && self.body && damageInfo != null)
            {
                // A client owner can send attacks during the one-way latency
                // before the Reanimate event reaches it. Reject those hits
                // server-side while the attacker is reanimating.
                if (NetworkServer.active && damageInfo.attacker &&
                    damageInfo.attacker != self.gameObject)
                {
                    TerminusApoptosis attackerApoptosis =
                        damageInfo.attacker.GetComponent<TerminusApoptosis>();
                    if (attackerApoptosis && attackerApoptosis.IsReanimating)
                    {
                        damageInfo.damage = 0f;
                        damageInfo.force = Vector3.zero;
                        damageInfo.rejected = true;
                        orig(self, damageInfo);
                        return;
                    }
                }
                EntityStateMachine utility = EntityStateMachine.FindByCustomName(self.gameObject, "Utility");
                bool shatterfall = utility && utility.state is TerminusSurvivor.SkillStates.Shatterfall;
                EntityStateMachine special = EntityStateMachine.FindByCustomName(self.gameObject, "Special");
                TerminusSurvivor.SkillStates.UndyingOath oath = special
                    ? special.state as TerminusSurvivor.SkillStates.UndyingOath : null;
                TerminusSurvivor.SkillStates.AbyssalRitual ritual = special
                    ? special.state as TerminusSurvivor.SkillStates.AbyssalRitual : null;
                bool oathKneeling = oath != null && oath.IsKneeling;
                bool ritualing = ritual != null && ritual.IsChanneling;
                if (ritualing)
                {
                    damageInfo.force = Vector3.zero;
                    // Dismissal has no extra damage taken. Only the normal kneel
                    // gets the 70% damage reduction.
                    if (!ritual.IsDismissal)
                        damageInfo.damage *= 1f - Mathf.Clamp01(
                            TerminusTuning.AbyssalRitualDamageReduction);
                }
                else if (self.body)
                {
                    // Post-kneel protection lingers for a short time and fades.
                    TerminusAbyssalEmpowering linger =
                        self.body.GetComponent<TerminusAbyssalEmpowering>();
                    if (linger && linger.RitualLingerRemaining > 0f)
                    {
                        float duration = Mathf.Max(0.01f,
                            TerminusTuning.AbyssalRitualLingerDuration);
                        float lingeringReduction = TerminusTuning.AbyssalRitualDamageReduction *
                            Mathf.Clamp01(linger.RitualLingerRemaining / duration);
                        damageInfo.damage *= 1f - Mathf.Clamp01(lingeringReduction);
                    }
                }
                if (oathKneeling)
                {
                    damageInfo.force = Vector3.zero;
                    int channelStacks = TerminusBuffs.Oath
                        ? self.body.GetBuffCount(TerminusBuffs.Oath.buffIndex) : 0;
                    float channelReduction = Mathf.Max(
                        TerminusTuning.UndyingOathMinChannelDamageReduction,
                        TerminusTuning.UndyingOathDamageReduction -
                        channelStacks * TerminusTuning.UndyingOathChannelDamageReductionLossPerThreshold);
                    damageInfo.damage *= 1f - Mathf.Clamp01(channelReduction);
                    // Oathbound Counter: any real enemy hit triggers a
                    // shockwave back at the source and adds an Oath stack.
                    if (NetworkServer.active && damageInfo.attacker &&
                        damageInfo.attacker != self.gameObject && damageInfo.damage > 0f)
                    {
                        DamageType flags = damageInfo.damageType.damageType;
                        if ((flags & (DamageType.DoT | DamageType.FallDamage |
                                      DamageType.OutOfBounds)) == 0)
                        {
                            CharacterBody attackerBody =
                                damageInfo.attacker.GetComponent<CharacterBody>();
                            bool sameTeam = attackerBody && attackerBody.teamComponent &&
                                self.body.teamComponent &&
                                attackerBody.teamComponent.teamIndex ==
                                self.body.teamComponent.teamIndex;
                            if (!sameTeam)
                            {
                                Vector3 source = attackerBody
                                    ? attackerBody.corePosition
                                    : damageInfo.position;
                                Networking.NetServerActions.SendOathCounter(self.body, source);
                            }
                        }
                    }
                }
                if (!oathKneeling && TerminusBuffs.Oath)
                {
                    int oathStacks = self.body.GetBuffCount(TerminusBuffs.Oath.buffIndex);
                    if (oathStacks > 0)
                        damageInfo.damage *= 1f - Mathf.Clamp01(oathStacks *
                            TerminusTuning.UndyingOathDamageReductionPerStack);
                }
                // Heavy body: only a fraction of knockback lands, and none during
                // Shatterfall or the Undying Oath kneel.
                if (self.body.GetComponent<TerminusActionLock>())
                {
                    if (shatterfall)
                    {
                        damageInfo.force = Vector3.zero;
                        // Shatterfall cancels fall damage.
                        if ((damageInfo.damageType.damageType & DamageType.FallDamage) != 0)
                            damageInfo.damage = 0f;
                    }
                    else if (!oathKneeling)
                        damageInfo.force *= 0.15f;
                }

                TerminusApoptosis apoptosis = self.body.GetComponent<TerminusApoptosis>();
                if (apoptosis)
                    apoptosis.TryInterceptLethal(damageInfo, self);

                TerminusAbyssalEnergyMeter siphon = self.body.GetComponent<TerminusAbyssalEnergyMeter>();
                if (siphon)
                    siphon.TryAbsorbHit(damageInfo);

            }

            orig(self, damageInfo);

            // Undying is health-conditional, so refresh stats after damage.
            if (self && self.body && self.body.GetComponent<TerminusTalent>())
                self.body.MarkAllStatsDirty();
        }

        static void OnSetStun(On.RoR2.SetStateOnHurt.orig_SetStun orig,
            SetStateOnHurt self, float duration)
        {
            if (self)
            {
                EntityStateMachine special = EntityStateMachine.FindByCustomName(self.gameObject, "Special");
                TerminusSurvivor.SkillStates.UndyingOath oath = special
                    ? special.state as TerminusSurvivor.SkillStates.UndyingOath : null;
                TerminusSurvivor.SkillStates.AbyssalRitual ritual = special
                    ? special.state as TerminusSurvivor.SkillStates.AbyssalRitual : null;
                if ((oath != null && oath.IsKneeling) || (ritual != null && ritual.IsChanneling))
                    return;
            }
            orig(self, duration);
        }

        static void OnCharacterDeath(DamageReport report)
        {
            if (!NetworkServer.active || report == null)
                return;

            CharacterBody attacker = report.attackerBody;
            CharacterBody victim = report.victimBody;
            if (!victim)
                return;

            if (attacker)
            {
                TerminusApoptosis apoptosis = attacker.GetComponent<TerminusApoptosis>();
                if (apoptosis)
                    apoptosis.AddFromKill(victim);
                TerminusUndying undying = attacker.GetComponent<TerminusUndying>();
                if (undying)
                    undying.AddKill(victim);
                if (attacker.GetComponent<TerminusTalent>() && TerminusBuffs.Oath &&
                    attacker.GetBuffCount(TerminusBuffs.Oath.buffIndex) > 0)
                {
                    TerminusOathChargeBar oathState = attacker.GetComponent<TerminusOathChargeBar>();
                    float current = oathState ? oathState.lastBuffDuration
                        : TerminusTuning.UndyingOathMaxBuffDuration;
                    float extended = Mathf.Min(TerminusTuning.UndyingOathMaxBuffDuration,
                        current + TerminusTuning.UndyingOathKillBuffExtension);
                    if (oathState)
                        oathState.lastBuffDuration = extended;
                    // Extend existing stacks without adding a new stack.
                    attacker.SetTimedBuffDurationIfPresent(TerminusBuffs.Oath, extended, true);
                    Log.Debug("Abilities", $"Oath kill extension duration={extended:0.##}");
                }
            }

            // Any other Terminus that damaged the victim recently gets the
            // Apoptosis kill gain as an assist. Undying stacks stay kill-only.
            System.Collections.Generic.List<CharacterBody> assists =
                TerminusAssistTracker.TakeAssists(victim, attacker);
            for (int i = 0; i < assists.Count; i++)
            {
                CharacterBody helper = assists[i];
                if (!helper || helper == attacker)
                    continue;
                TerminusApoptosis helperApoptosis = helper.GetComponent<TerminusApoptosis>();
                if (helperApoptosis)
                    helperApoptosis.AddFromKill(victim);
            }
        }

        static void OnHudAwake(On.RoR2.UI.HUD.orig_Awake orig, RoR2.UI.HUD self)
        {
            orig(self);
            if (TerminusConfig.UseHudElement == null || !TerminusConfig.UseHudElement.Value)
                return;
            try
            {
                AssetBundle bundle = TerminusSurvivor.Survivors.Terminus.TerminusSurvivor.instance != null
                    ? TerminusSurvivor.Survivors.Terminus.TerminusSurvivor.instance.assetBundle : null;
                GameObject prefab = bundle ? bundle.LoadAsset<GameObject>("TerminusHud") : null;
                if (!prefab || !self.mainContainer)
                    return;
                GameObject instance = UnityEngine.Object.Instantiate(prefab, self.mainContainer.transform);
                TerminusHudElement element = instance.GetComponent<TerminusHudElement>();
                if (!element)
                    element = instance.AddComponent<TerminusHudElement>();
                element.hud = self;
            }
            catch (System.Exception exception)
            {
                Log.Warning("Terminus HUD setup failed: " + exception.Message);
            }
        }

        static void OnStageStart(Stage stage)
        {
            // Masters survive stage changes even though bodies are respawned.
            // Roll each master's Undying stage stacks before/independently of
            // any new body, so a body spawned after this event still sees the
            // converted permanent stacks.
            var masters = CharacterMaster.readOnlyInstancesList;
            for (int i = 0; i < masters.Count; i++)
            {
                CharacterMaster master = masters[i];
                if (!master)
                    continue;
                TerminusPersistentState persistent = master.GetComponent<TerminusPersistentState>();
                if (persistent)
                    persistent.BeginStage(TerminusPersistentState.CurrentStageKey());
                if (NetworkServer.active)
                    TerminusAssistTracker.Clear();
            }
            TerminusApoptosis[] all = UnityEngine.Object.FindObjectsOfType<TerminusApoptosis>();
            for (int i = 0; i < all.Length; i++)
                all[i].ResetForStage();
            TerminusUndying[] undying = UnityEngine.Object.FindObjectsOfType<TerminusUndying>();
            for (int i = 0; i < undying.Length; i++)
                undying[i].OnStageStart();
        }

        static readonly System.Reflection.PropertyInfo AttackSpeedProperty =
            typeof(CharacterBody).GetProperty("attackSpeed",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.PropertyInfo DamageProperty =
            typeof(CharacterBody).GetProperty("damage",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo AttackSpeedField =
            typeof(CharacterBody).GetField("<attackSpeed>k__BackingField",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        static readonly System.Reflection.FieldInfo DamageField =
            typeof(CharacterBody).GetField("<damage>k__BackingField",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        static void OnRecalculateStats(On.RoR2.CharacterBody.orig_RecalculateStats orig, CharacterBody self)
        {
            orig(self);
            TerminusSeethingRage seethingRage = self ? self.GetComponent<TerminusSeethingRage>() : null;
            if (seethingRage)
                seethingRage.ApplyScaleDuringRecalc();
            TerminusCalamityCharge charges = self ? self.GetComponent<TerminusCalamityCharge>() : null;
            if (charges)
                charges.CaptureAfterRecalc();
            ApplyFleetingConversion(self);
        }

        /// <summary>
        /// Fleeting: external attack speed bonuses (items, buffs, other mods)
        /// do not make Terminus swing faster. They convert into damage at
        /// FleetingAttackSpeedToDamageFraction (66%). Undying's charge attack
        /// speed and Seething Rage's attack speed curve stay real attack speed.
        /// </summary>
        static void ApplyFleetingConversion(CharacterBody self)
        {
            if (!self)
                return;
            TerminusTalent talent = self.GetComponent<TerminusTalent>();
            if (!talent)
                return;
            if (AttackSpeedField == null || DamageField == null)
            {
                Log.Warning("Fleeting cannot find CharacterBody attackSpeed/damage backing fields.");
                return;
            }

            // Undying no longer has an attack speed per charge. Only Seething
            // Rage's own attack speed curve is exempt from Fleeting.
            float undyingBonus = 0f;
            float seethingBonus = 0f;
            if (talent.Active == TerminusTalent.Talent.SeethingRage)
            {
                TerminusApoptosis apoptosis = self.GetComponent<TerminusApoptosis>();
                if (apoptosis)
                {
                    float percent = Mathf.Clamp(apoptosis.apoptosis, 0f, 100f);
                    seethingBonus = percent * TerminusTuning.SeethingRageAttackSpeedPerPercent;
                }
            }

            float baseSpeed = self.baseAttackSpeed +
                self.levelAttackSpeed * Mathf.Max(0f, self.level - 1f);
            if (baseSpeed <= 0.0001f)
                return;
            float totalMultiplier = self.attackSpeed / baseSpeed;
            float externalBonus = totalMultiplier - 1f - undyingBonus - seethingBonus;
            if (externalBonus <= 0.001f)
                return;

            float allowedMultiplier = Mathf.Max(0.1f, 1f + undyingBonus + seethingBonus);
            try
            {
                float ratio = Mathf.Max(0f, TerminusTuning.FleetingAttackSpeedToDamageFraction);
                float oldDamage = self.damage;
                AttackSpeedField.SetValue(self, baseSpeed * allowedMultiplier);
                DamageField.SetValue(self, oldDamage * (1f + externalBonus * ratio));
                Log.Debug("Talents",
                    $"Fleeting converted attack speed +{externalBonus:0.###} into damage x{1f + externalBonus * ratio:0.###} " +
                    $"(base={baseSpeed:0.###} oldSpeed={totalMultiplier * baseSpeed:0.###} attack={self.attackSpeed:0.###} " +
                    $"damage={oldDamage:0.###}->{self.damage:0.###} seething={seethingBonus:0.###})");
            }
            catch (System.Exception exception)
            {
                Log.Warning("Could not apply Fleeting conversion: " + exception.Message);
            }
        }

        static bool IsOathKneeling(CharacterBody body)
        {
            if (!body)
                return false;
            EntityStateMachine special = EntityStateMachine.FindByCustomName(body.gameObject, "Special");
            TerminusSurvivor.SkillStates.UndyingOath oath = special
                ? special.state as TerminusSurvivor.SkillStates.UndyingOath : null;
            TerminusSurvivor.SkillStates.AbyssalRitual ritual = special
                ? special.state as TerminusSurvivor.SkillStates.AbyssalRitual : null;
            return (oath != null && oath.IsKneeling) || (ritual != null && ritual.IsChanneling);
        }

        static void GetStatCoefficients(CharacterBody self, RecalculateStatsAPI.StatHookEventArgs args)        {
            if (!self)
                return;

            TerminusCalamityCharge charges = self.GetComponent<TerminusCalamityCharge>();
            TerminusTalent talent = self.GetComponent<TerminusTalent>();
            // Larger bodies jump a little stronger so they can still climb.
            float sizeFactor = TerminusSeethingRage.RangeScaleFactor(self);
            if (sizeFactor > 1f)
                args.jumpPowerMultAdd += (sizeFactor - 1f) * TerminusTuning.JumpPowerScalePerSize;
            if (charges && talent && talent.Active == TerminusTalent.Talent.Undying)
            {
                args.armorAdd += charges.ArmorBonus;
                TerminusUndying undying = self.GetComponent<TerminusUndying>();
                if (undying)
                {
                    // Base health increase, not a health% bonus. Multiplicative
                    // health items and health% stat sources scale this value.
                    args.baseHealthAdd += self.baseMaxHealth * undying.TotalStacks *
                        TerminusTuning.UndyingHealthFractionPerKillStack;
                }
            }

            TerminusApoptosis apoptosis = self.GetComponent<TerminusApoptosis>();
            if (apoptosis && apoptosis.IsReanimating)
            {
                // No movement at all during the reanimate sequence.
                args.moveSpeedRootCount++;
            }
            // Base +20% move speed applies while Abyssal Empowering is active,
            // whether from the purple bar or from Abyssal Ritual. Spending the
            // bar on the ritual adds its own scaling move speed bonus on top.
            if (TerminusAbyssalEmpowering.IsEmpowered(self))
            {
                args.moveSpeedMultAdd += TerminusTuning.AbyssalEmpoweringMoveSpeedBonus +
                    TerminusAbyssalEmpowering.RitualMoveSpeedBonus(self);
            }
            if (TerminusBuffs.Oath && !IsOathKneeling(self))
            {
                int oathStacks = self.GetBuffCount(TerminusBuffs.Oath.buffIndex);
                if (oathStacks > 0)
                    args.damageMultAdd += oathStacks * TerminusTuning.UndyingOathDamageBonusPerStack;
            }
            if (talent && talent.Active == TerminusTalent.Talent.SeethingRage && apoptosis)
            {
                // Apoptosis scales the giant form from 0 to 100 percent.
                float percent = Mathf.Clamp(apoptosis.apoptosis, 0f, 100f);
                args.moveSpeedMultAdd += percent * TerminusTuning.SeethingRageMoveSpeedPerPercent;
                args.attackSpeedMultAdd += percent * TerminusTuning.SeethingRageAttackSpeedPerPercent;
                args.armorAdd += percent * TerminusTuning.SeethingRageArmorPerPercent;
                args.damageMultAdd += percent * TerminusTuning.SeethingRageDamagePerPercent;
                // Overcharge adds no stats: it only fuels the Rage sacrifice.
                TerminusSeethingRage rage = self.GetComponent<TerminusSeethingRage>();
                if (rage)
                    args.damageMultAdd += rage.RageBonus;
            }
        }
    }
}
