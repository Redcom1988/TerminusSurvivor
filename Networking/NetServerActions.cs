using R2API.Networking;
using R2API.Networking.Interfaces;
using RoR2;
using TerminusSurvivor.Modules;
using TerminusSurvivor.Components;
using TerminusSurvivor;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Networking
{
    /// <summary>Client -> server authoritative side effects (heals, charges,
    /// Apoptosis, debuffs, knockback, slows) that are not carried by damage messages.</summary>
    public class NetServerActions : INetMessage
    {
        byte kind;
        NetworkInstanceId bodyNetId;
        NetworkInstanceId targetNetId;
        Vector3 position;
        Vector3 forward;
        float f1;
        float f2;
        float f3;
        int i1;
        int i2;
        bool b1;

        public NetServerActions()
        {
        }

        static NetServerActions Make(byte kind, CharacterBody body)
        {
            NetworkIdentity identity = body ? body.GetComponent<NetworkIdentity>() : null;
            if (!identity)
                return null;
            return new NetServerActions { kind = kind, bodyNetId = identity.netId };
        }

        public void Serialize(NetworkWriter w)
        {
            w.Write(kind);
            w.Write(bodyNetId);
            switch (kind)
            {
                case 0: // AxeHit
                    w.Write(i1); w.Write(b1);
                    break;
                case 1: // BlastHit
                case 4: // ConsumeCharge
                    if (kind == 4) w.Write(i1);
                    break;
                case 2: // Slam
                    w.Write(position); w.Write(f1); w.Write(f2); w.Write(f3);
                    w.Write(i1); w.Write(i2); w.Write(b1);
                    break;
                case 3: // FaultLine
                    w.Write(position); w.Write(forward); w.Write(f1);
                    break;
                case 5: // SpendAllSiphon (no payload)
                    break;
                case 7: // SpendAllCharges (no payload)
                    break;
                case 6: // OathRise (crush flag + Oath stack count)
                    w.Write(b1); w.Write(i1);
                    break;
                case 8: // OathTick (no payload)
                    break;
                case 9: // OathCounter
                    w.Write(position);
                    break;
                case 10: // AbyssalEmpowering (bool + ritual overcharge tier)
                    w.Write(b1); w.Write(i1);
                    break;
                default:
                    w.Write(targetNetId); w.Write(position); w.Write(forward);
                    w.Write(f1); w.Write(f2); w.Write(f3); w.Write(i1); w.Write(i2); w.Write(b1);
                    break;
            }
        }

        public void Deserialize(NetworkReader r)
        {
            kind = r.ReadByte();
            bodyNetId = r.ReadNetworkId();
            switch (kind)
            {
                case 0:
                    i1 = r.ReadInt32(); b1 = r.ReadBoolean();
                    break;
                case 1:
                    break;
                case 2:
                    position = r.ReadVector3(); f1 = r.ReadSingle(); f2 = r.ReadSingle();
                    f3 = r.ReadSingle(); i1 = r.ReadInt32(); i2 = r.ReadInt32(); b1 = r.ReadBoolean();
                    break;
                case 3:
                    position = r.ReadVector3(); forward = r.ReadVector3(); f1 = r.ReadSingle();
                    break;
                case 4:
                    i1 = r.ReadInt32();
                    break;
                case 5:
                    break;
                case 7:
                    break;
                case 6:
                    b1 = r.ReadBoolean(); i1 = r.ReadInt32();
                    break;
                case 8:
                    break;
                case 9:
                    position = r.ReadVector3();
                    break;
                case 10:
                    b1 = r.ReadBoolean(); i1 = r.ReadInt32();
                    break;
                default:
                    targetNetId = r.ReadNetworkId(); position = r.ReadVector3(); forward = r.ReadVector3();
                    f1 = r.ReadSingle(); f2 = r.ReadSingle(); f3 = r.ReadSingle();
                    i1 = r.ReadInt32(); i2 = r.ReadInt32(); b1 = r.ReadBoolean();
                    break;
            }
        }

        public static void SendSlam(CharacterBody body, Vector3 position, float radius,
            float stunDuration, int hits, int kills, bool crush, bool isFaultLine, float slamDamage)
        {
            NetServerActions msg = Make((byte)(isFaultLine ? 3 : 2), body);
            if (msg == null) return;
            msg.position = position;
            msg.f1 = radius;
            msg.f2 = stunDuration;
            msg.f3 = slamDamage;
            msg.i1 = hits;
            msg.i2 = kills;
            msg.b1 = crush;
            msg.SendOrApply();
        }

        public static void SendConsumeCharge(CharacterBody body, int count = 1)
        {
            NetServerActions msg = Make(4, body);
            if (msg == null) return;
            msg.i1 = Mathf.Max(1, count);
            msg.SendOrApply();
        }

        public static void SendSpendAllCharges(CharacterBody body)
        {
            NetServerActions msg = Make(7, body);
            if (msg == null) return;
            msg.SendOrApply();
        }

        public static void SendOathRise(CharacterBody body, bool crush, int stacks)
        {
            NetServerActions msg = Make(6, body);
            if (msg == null) return;
            msg.b1 = crush;
            msg.i1 = Mathf.Max(0, stacks);
            msg.SendOrApply();
        }

        public static void SendOathTick(CharacterBody body)
        {
            NetServerActions msg = Make(8, body);
            if (msg == null) return;
            msg.SendOrApply();
        }

        public static void SendOathCounter(CharacterBody body, Vector3 sourcePosition)
        {
            NetServerActions msg = Make(9, body);
            if (msg == null) return;
            msg.position = sourcePosition;
            msg.SendOrApply();
        }

        public static void SendDelayedSphere(CharacterBody body, Vector3 position,
            float radius, float damage, float delay, bool crush)
        {
            NetServerActions msg = Make(11, body);
            if (msg == null) return;
            msg.position = position;
            msg.forward = position;
            msg.f1 = radius;
            msg.f2 = damage;
            msg.f3 = delay;
            msg.i1 = 0;
            msg.b1 = crush;
            msg.SendOrApply();
        }

        public static void SendDelayedLine(CharacterBody body, Vector3 start, Vector3 end,
            float radius, float damage, float delay)
        {
            NetServerActions msg = Make(11, body);
            if (msg == null) return;
            msg.position = start;
            msg.forward = end;
            msg.f1 = radius;
            msg.f2 = damage;
            msg.f3 = delay;
            msg.i1 = 1;
            msg.b1 = false;
            msg.SendOrApply();
        }

        public static void SendAbyssalEmpowering(CharacterBody body, bool value, int ritualPercent = 0)
        {
            NetServerActions msg = Make(10, body);
            if (msg == null) return;
            msg.b1 = value;
            msg.i1 = Mathf.Clamp(ritualPercent, 0, 100);
            msg.SendOrApply();
        }

        public static void SendFaultLine(CharacterBody body, Vector3 start, Vector3 end, float radius)
        {
            NetServerActions msg = Make(3, body);
            if (msg == null) return;
            msg.position = start;
            msg.forward = end;
            msg.f1 = radius;
            msg.SendOrApply();
        }

        void SendOrApply()
        {
            Log.Debug("Networking", $"Send kind={kind} server={NetworkServer.active} client={NetworkClient.active} bodyNetId={bodyNetId}");
            if (NetworkServer.active)
                Apply();
            else
                this.Send(NetworkDestination.Server);
        }

        public void OnReceived()
        {
            Log.Debug("Networking", $"Receive kind={kind} server={NetworkServer.active} client={NetworkClient.active}");
            if (!NetworkServer.active)
                return;
            Apply();
        }

        void Apply()
        {
            GameObject obj = Util.FindNetworkObject(bodyNetId);
            CharacterBody body = obj ? obj.GetComponent<CharacterBody>() : null;
            if (!body)
                return;
            TerminusApoptosis reanimating = body.GetComponent<TerminusApoptosis>();
            if (reanimating && reanimating.IsReanimating)
                return;
            switch (kind)
            {
                case 0:
                {
                    int hits = Mathf.Max(0, i1);
                    TerminusCalamityCharge charges = body.GetComponent<TerminusCalamityCharge>();
                    if (charges && hits > 0)
                    {
                        int chargeHits = Mathf.Min(hits, TerminusTuning.AxeChargeHitsPerSwingCap);
                        for (int i = 0; i < chargeHits; i++)
                            charges.AddCharge(TerminusTuning.AxeChargeFractionPerHit);
                    }
                    if (body.healthComponent && hits > 0)
                    {
                        int healHits = Mathf.Min(hits, TerminusTuning.AxeHealHitsPerSwingCap);
                        float per = b1 ? TerminusTuning.ComboHealFractionPerHit : TerminusTuning.AxeHealFractionPerHit;
                        TerminusHealth.HealFraction(body.healthComponent, per * healHits);
                    }
                    TerminusApoptosis.AddFromHit(body, TerminusTuning.ApoptosisHitGain * hits);
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    TerminusFleeting.Apply(body, TerminusTuning.FleetingRadius * sizeScale, sizeScale);
                    break;
                }
                case 1:
                {
                    TerminusApoptosis.AddFromHit(body, TerminusTuning.ApoptosisHitGain);
                    if (body.healthComponent)
                        TerminusHealth.HealFraction(body.healthComponent, TerminusTuning.BlastHealFraction);
                    TerminusAbyssalEnergyMeter.RefundHitEnergy(body, 1,
                        TerminusTuning.BlastMeterRefundFraction);
                    break;
                }
                case 2:
                {
                    float radius = f1;
                    float stunDuration = f2;
                    bool crush = b1;
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    TerminusFleeting.Apply(body, Mathf.Max(radius, TerminusTuning.FleetingRadius * sizeScale), sizeScale);
                    TeamIndex team = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player;
                    Collider[] overlaps = Physics.OverlapSphere(position, radius,
                        LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
                    System.Collections.Generic.HashSet<HealthComponent> seen =
                        new System.Collections.Generic.HashSet<HealthComponent>();
                    for (int i = 0; i < overlaps.Length; i++)
                    {
                        HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                        HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                        if (!health || !health.body || health == body.healthComponent || seen.Contains(health))
                            continue;
                        if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                            continue;
                        if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                            continue;
                        seen.Add(health);
                        if (crush)
                        {
                            SetStateOnHurt hurt = health.body.GetComponent<SetStateOnHurt>();
                            if (hurt && hurt.canBeStunned)
                                hurt.SetStun(stunDuration);
                            else
                                health.body.AddTimedBuff(RoR2Content.Buffs.Weak, TerminusTuning.CrushWeakenDuration);
                            CharacterMotor motor = health.body.characterMotor;
                            if (motor)
                            {
                                Vector3 pull = position - health.body.corePosition;
                                pull.y = 0f;
                                if (pull.sqrMagnitude < 0.01f) pull = Vector3.up;
                                pull = (pull.normalized + Vector3.up * 0.35f).normalized;
                                motor.ApplyForce(pull * 900f + Vector3.up * TerminusTuning.CrushLaunchForce, true, false);
                            }
                            health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
                        }
                        else
                        {
                            health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
                        }
                    }
                    if (crush && body.skillLocator && body.skillLocator.utility && i1 > 0)
                    {
                        float reduction = TerminusTuning.CrushCooldownPerHit * i1 +
                            TerminusTuning.CrushCooldownPerKill * i2;
                        GenericSkill utility = body.skillLocator.utility;
                        utility.rechargeStopwatch = Mathf.Min(utility.GetFinalRechargeInterval(),
                            utility.rechargeStopwatch + reduction);
                    }
                    TerminusApoptosis.AddFromHit(body, TerminusTuning.ApoptosisHitGain * i1);
                    // Shatterfall no longer heals on hit. Its hits restore
                    // Abyssal Energy through the base hit refund.
                    TerminusAbyssalEnergyMeter.RefundHitEnergy(body, i1);
                    if (crush)
                    {
                        // The client owner cannot spawn server-only follow-ups.
                        float slamDamage = f3 > 0f
                            ? f3
                            : body.damage * TerminusTuning.ShatterfallDamageCoefficient *
                              TerminusTuning.CrushDamageMultiplier;
                        TerminusShockwaveSequence.Spawn(body, position, slamDamage, radius);
                    }
                    break;
                }
                case 3:
                {
                    Vector3 end = forward;
                    TeamIndex team = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player;
                    Collider[] hits = Physics.OverlapCapsule(position, end, f1,
                        LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
                    System.Collections.Generic.HashSet<HealthComponent> seen =
                        new System.Collections.Generic.HashSet<HealthComponent>();
                    for (int i = 0; i < hits.Length; i++)
                    {
                        HurtBox hurtBox = hits[i] ? hits[i].GetComponent<HurtBox>() : null;
                        HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                        if (!health || !health.body || health == body.healthComponent || seen.Contains(health))
                            continue;
                        if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                            continue;
                        if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                            continue;
                        seen.Add(health);
                        health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
                    }
                    break;
                }
                case 4:
                {
                    TerminusCalamityCharge charges = body.GetComponent<TerminusCalamityCharge>();
                    if (charges)
                    {
                        int consume = Mathf.Clamp(i1, 1, TerminusTuning.MaxCharges + 8);
                        for (int i = 0; i < consume; i++)
                            charges.ConsumeOne();
                    }
                    break;
                }
                case 6:
                {
                    // Oathbound Counter rise: grounding pulse, big slam at 5
                    // stacks, or a Crush slam with the Crush talent.
                    bool crush = b1;
                    int stacks = Mathf.Clamp(i1, 0, TerminusTuning.UndyingOathMaxStacks);
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    Vector3 pulsePosition = body.gameObject.transform.position;
                    float radius = (crush ? TerminusTuning.CrushRadius
                        : stacks >= TerminusTuning.UndyingOathMaxStacks
                            ? TerminusTuning.UndyingOathMaxStackRiseRadius
                            : TerminusTuning.UndyingOathPulseRadius) * sizeScale;
                    TerminusSeethingRage rage = body.GetComponent<TerminusSeethingRage>();
                    float rageMult = 1f + (rage ? rage.RageBonus : 0f);
                    if (crush)
                    {
                        float slamDamage = body.damage *
                            TerminusTuning.UndyingOathCrushDamageCoefficient *
                            TerminusTuning.CrushDamageMultiplier * rageMult;
                        ApplyOathCrushPulse(body, pulsePosition, radius, slamDamage);
                    }
                    else if (stacks >= TerminusTuning.UndyingOathMaxStacks)
                    {
                        float slamDamage = body.damage *
                            TerminusTuning.UndyingOathMaxStackRiseDamageCoefficient * rageMult;
                        ApplyOathCrushPulse(body, pulsePosition, radius, slamDamage);
                    }
                    else
                    {
                        ApplyOathGrounding(body, pulsePosition, radius,
                            TerminusTuning.UndyingOathPulseGroundDuration);
                    }
                    break;
                }
                case 7:
                {
                    TerminusCalamityCharge charges = body.GetComponent<TerminusCalamityCharge>();
                    if (charges)
                        charges.SpendAll();
                    break;
                }
                case 8:
                {
                    // One completed second of Oathbound Counter: apply rewards,
                    // cap Oath stacks at 5, and add a short barrier.
                    if (body.healthComponent)
                    {
                        TerminusHealth.HealFraction(body.healthComponent,
                            TerminusTuning.UndyingOathHealPerInterval);
                        if (TerminusTuning.UndyingOathBarrierPerInterval > 0f)
                            body.healthComponent.AddBarrier(
                                TerminusHealth.EffectiveMaxHealth(body.healthComponent) *
                                TerminusTuning.UndyingOathBarrierPerInterval);
                    }
                    TerminusCalamityCharge oathCharges = body.GetComponent<TerminusCalamityCharge>();
                    if (oathCharges)
                    {
                        float chargeGain = TerminusTuning.UndyingOathChargeFractionPerInterval;
                        if (TerminusTalent.Has(body, TerminusTalent.Talent.Undying))
                            chargeGain *= TerminusTuning.UndyingAbyssalChargeGainMultiplier;
                        oathCharges.AddCharge(chargeGain);
                    }
                    int maxStacks = Mathf.Max(1, TerminusTuning.UndyingOathMaxStacks);
                    int currentStacks = TerminusBuffs.Oath
                        ? Mathf.Clamp(body.GetBuffCount(TerminusBuffs.Oath.buffIndex), 0, maxStacks) : 0;
                    int tickIndex = Mathf.Clamp(currentStacks + 1, 1, maxStacks);
                    if (TerminusBuffs.Oath)
                    {
                        float t = maxStacks <= 1 ? 1f : (tickIndex - 1) / (float)(maxStacks - 1);
                        float duration = currentStacks >= maxStacks
                            ? TerminusTuning.UndyingOathMaxBuffDuration
                            : Mathf.Lerp(TerminusTuning.UndyingOathMinBuffDuration,
                                TerminusTuning.UndyingOathMaxBuffDuration, t);
                        TerminusOathChargeBar oathState = body.GetComponent<TerminusOathChargeBar>();
                        if (oathState)
                            oathState.lastBuffDuration = duration;
                        if (currentStacks < maxStacks)
                            body.AddTimedBuff(TerminusBuffs.Oath, duration);
                        // Refresh every existing Oath stack to the new full duration.
                        body.SetTimedBuffDurationIfPresent(TerminusBuffs.Oath, duration, true);
                    }
                    bool crush = TerminusTalent.Has(body, TerminusTalent.Talent.Crush);
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    Vector3 pulsePosition = body.gameObject.transform.position;
                    float radius = TerminusTuning.UndyingOathPulseRadius * sizeScale;
                    if (crush)
                    {
                        TerminusSeethingRage rage = body.GetComponent<TerminusSeethingRage>();
                        float growth = 1f + (tickIndex - 1) *
                            TerminusTuning.UndyingOathCrushTickDamageGrowth;
                        float slamDamage = body.damage *
                            TerminusTuning.UndyingOathCrushDamageCoefficient *
                            TerminusTuning.CrushDamageMultiplier * growth *
                            (1f + (rage ? rage.RageBonus : 0f));
                        ApplyOathCrushPulse(body, pulsePosition, radius, slamDamage);
                    }
                    else
                    {
                        ApplyOathGrounding(body, pulsePosition, radius,
                            TerminusTuning.UndyingOathPulseGroundDuration);
                    }
                    Log.Debug("Abilities", $"Oath tick={tickIndex} stacks={currentStacks} crush={crush}");
                    break;
                }
                case 10:
                {
                    TerminusAbyssalEmpowering.SetRitualOverchargePercent(body,
                        b1 ? Mathf.Clamp(i1, 0, 100) : 0);
                    TerminusAbyssalEmpowering.SetEmpowered(body, b1);
                    if (b1 && i1 > 0)
                    {
                        TerminusAbyssalEnergyMeter meter = body.GetComponent<TerminusAbyssalEnergyMeter>();
                        if (meter)
                            meter.ClearOvercharge();
                    }
                    if (b1)
                    {
                        TerminusAbyssalEmpowering emp = body.GetComponent<TerminusAbyssalEmpowering>();
                        if (emp)
                            emp.StartRitualLinger(TerminusTuning.AbyssalRitualLingerDuration);
                        TerminusAbyssalEmpowering.RitualRisePush(body);
                    }
                    break;
                }
                case 11:
                {
                    if (i1 != 0)
                        TerminusDelayedBlast.SpawnLine(body, position, forward, f1, f2, f3);
                    else
                        TerminusDelayedBlast.SpawnSphere(body, position, f1, f2, f3, b1);
                    break;
                }
                case 9:
                {
                    // Oathbound Counter: a hit taken while kneeling strikes
                    // back at the source and adds an Oath stack.
                    EntityStateMachine special = EntityStateMachine.FindByCustomName(
                        body.gameObject, "Special");
                    TerminusSurvivor.SkillStates.UndyingOath oath = special
                        ? special.state as TerminusSurvivor.SkillStates.UndyingOath : null;
                    if (oath == null || !oath.IsKneeling)
                        break;
                    TerminusHitTracker tracker = body.GetComponent<TerminusHitTracker>();
                    if (!tracker)
                        tracker = body.gameObject.AddComponent<TerminusHitTracker>();
                    if (Time.time - tracker.lastOathCounterTime <
                        TerminusTuning.UndyingOathCounterCooldown)
                        break;
                    tracker.lastOathCounterTime = Time.time;
                    int stacks = TerminusBuffs.Oath
                        ? body.GetBuffCount(TerminusBuffs.Oath.buffIndex) : 0;
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    float radius = TerminusTuning.UndyingOathCounterRadius * sizeScale;
                    float coefficient = TerminusTuning.UndyingOathCounterBaseDamageCoefficient +
                        stacks * TerminusTuning.UndyingOathCounterDamagePerStack;
                    TerminusSeethingRage rage = body.GetComponent<TerminusSeethingRage>();
                    bool raging = rage && rage.RageBonus > 0f;
                    if (raging)
                        coefficient *= 1f + rage.RageBonus;
                    TeamIndex team = body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player;
                    BlastAttack.Result counterResult = new BlastAttack
                    {
                        attacker = body.gameObject,
                        inflictor = body.gameObject,
                        baseDamage = body.damage * coefficient,
                        baseForce = TerminusTuning.UndyingOathCounterForce,
                        radius = radius,
                        position = position,
                        procCoefficient = TerminusTuning.UndyingOathCounterProcCoefficient,
                        teamIndex = team,
                        falloffModel = BlastAttack.FalloffModel.None,
                        damageType = new DamageTypeCombo(DamageType.Generic,
                            DamageTypeExtended.Generic, DamageSource.Special),
                        crit = false
                    }.Fire();
                    TerminusAbyssalEnergyMeter.RefundHitEnergy(body, counterResult.hitCount);
                    GameObject counterFx = TerminusEffects.BlastExplosionFor(body, raging);
                    TerminusEffects.Spawn(counterFx, position, Quaternion.identity,
                        Mathf.Max(1f, radius / (TerminusTuning.UndyingOathCounterRadius *
                            TerminusSeethingRage.BaseSizeMultiplier)));
                    TerminusEffects.SpawnShake(position, 0.5f, 0.15f, 30f);
                    if (TerminusBuffs.Oath && stacks < TerminusTuning.UndyingOathMaxStacks)
                    {
                        int maxStacks = Mathf.Max(1, TerminusTuning.UndyingOathMaxStacks);
                        int newStacks = Mathf.Clamp(stacks + 1, 1, maxStacks);
                        float t = maxStacks <= 1 ? 1f : (newStacks - 1) / (float)(maxStacks - 1);
                        float duration = Mathf.Lerp(TerminusTuning.UndyingOathMinBuffDuration,
                            TerminusTuning.UndyingOathMaxBuffDuration, t);
                        TerminusOathChargeBar oathState = body.GetComponent<TerminusOathChargeBar>();
                        if (oathState)
                            oathState.lastBuffDuration = duration;
                        body.AddTimedBuff(TerminusBuffs.Oath, duration);
                        body.SetTimedBuffDurationIfPresent(TerminusBuffs.Oath, duration, true);
                    }
                    Log.Debug("Abilities",
                        $"Oath counter hit position={position} stacks={stacks} radius={radius:0.##}");
                    break;
                }

        void ApplyOathCrushPulse(CharacterBody oathBody, Vector3 position, float radius, float slamDamage)
        {
            TeamIndex team = oathBody.teamComponent ? oathBody.teamComponent.teamIndex : TeamIndex.Player;
            BlastAttack.Result pulseResult = new BlastAttack
            {
                attacker = oathBody.gameObject,
                inflictor = oathBody.gameObject,
                baseDamage = slamDamage,
                radius = radius,
                position = position,
                procCoefficient = TerminusTuning.UndyingOathCrushProcCoefficient,
                teamIndex = team,
                falloffModel = BlastAttack.FalloffModel.None,
                damageType = new DamageTypeCombo(DamageType.Generic,
                    DamageTypeExtended.Generic, DamageSource.Utility),
                crit = false
            }.Fire();
            TerminusAbyssalEnergyMeter.RefundHitEnergy(oathBody, pulseResult.hitCount);
            TerminusShockwaveSequence.Spawn(oathBody, position, slamDamage, radius);
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive ||
                    health == oathBody.healthComponent || seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                SetStateOnHurt hurt = health.body.GetComponent<SetStateOnHurt>();
                if (hurt && hurt.canBeStunned)
                    hurt.SetStun(TerminusTuning.CrushStun);
                else
                    health.body.AddTimedBuff(RoR2Content.Buffs.Weak,
                        TerminusTuning.CrushWeakenDuration);
                health.body.AddTimedBuff(RoR2Content.Buffs.Slow50, 3f);
            }
        }

        void ApplyOathGrounding(CharacterBody oathBody, Vector3 position, float radius, float duration)
        {
            TeamIndex team = oathBody.teamComponent ? oathBody.teamComponent.teamIndex : TeamIndex.Player;
            Collider[] overlaps = Physics.OverlapSphere(position, radius,
                LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Ignore);
            System.Collections.Generic.HashSet<HealthComponent> seen =
                new System.Collections.Generic.HashSet<HealthComponent>();
            for (int i = 0; i < overlaps.Length; i++)
            {
                HurtBox hurtBox = overlaps[i] ? overlaps[i].GetComponent<HurtBox>() : null;
                HealthComponent health = hurtBox ? hurtBox.healthComponent : null;
                if (!health || !health.body || !health.alive ||
                    health == oathBody.healthComponent || seen.Contains(health))
                    continue;
                if (health.body.teamComponent && health.body.teamComponent.teamIndex == team)
                    continue;
                if (!FriendlyFireManager.ShouldSplashHitProceed(health, team))
                    continue;
                seen.Add(health);
                TerminusGroundingController grounding =
                    health.body.GetComponent<TerminusGroundingController>();
                if (!grounding)
                    grounding = health.body.gameObject.AddComponent<TerminusGroundingController>();
                grounding.remaining = duration;
            }
        }
            }
        }
    }
}
