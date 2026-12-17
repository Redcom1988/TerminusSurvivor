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
                case 5: // Blight
                    w.Write(targetNetId);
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
                    targetNetId = r.ReadNetworkId();
                    break;
                default:
                    targetNetId = r.ReadNetworkId(); position = r.ReadVector3(); forward = r.ReadVector3();
                    f1 = r.ReadSingle(); f2 = r.ReadSingle(); f3 = r.ReadSingle();
                    i1 = r.ReadInt32(); i2 = r.ReadInt32(); b1 = r.ReadBoolean();
                    break;
            }
        }

        public static void SendAxeHit(CharacterBody body, int hits, bool combo, Vector3 position)
        {
            NetServerActions msg = Make(0, body);
            if (msg == null) return;
            msg.i1 = hits;
            msg.b1 = combo;
            msg.position = position;
            msg.SendOrApply();
        }

        public static void SendBlastHit(CharacterBody body)
        {
            // The owner's HUD meter updates immediately; the server value is
            // confirmed by the Siphon buff stack.
            if (!NetworkServer.active && body)
            {
                TerminusSiphonMeter siphon = body.GetComponent<TerminusSiphonMeter>();
                if (siphon && !siphon.active)
                    siphon.AddMeter(TerminusTuning.BlastMeterRefundPoints);
            }
            NetServerActions msg = Make(1, body);
            if (msg != null) msg.SendOrApply();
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

        public static void SendBlight(CharacterBody attacker, GameObject victim)
        {
            if (!attacker || !victim)
                return;
            NetworkIdentity victimIdentity = victim.GetComponent<NetworkIdentity>();
            if (!victimIdentity)
                return;
            NetServerActions msg = Make(5, attacker);
            if (msg == null) return;
            msg.targetNetId = victimIdentity.netId;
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
                        body.healthComponent.Heal(body.healthComponent.fullHealth * per * healHits, default);
                    }
                    TerminusApoptosis.AddFromHit(body, TerminusTuning.SeethingRageHitGain * hits);
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    TerminusFleeting.Apply(body, TerminusTuning.FleetingRadius * sizeScale);
                    break;
                }
                case 1:
                {
                    TerminusApoptosis.AddFromHit(body, TerminusTuning.SeethingRageHitGain);
                    if (body.healthComponent)
                        body.healthComponent.Heal(body.maxHealth * TerminusTuning.BlastHealFraction, default);
                    TerminusSiphonMeter siphon = body.GetComponent<TerminusSiphonMeter>();
                    if (siphon && !siphon.active)
                        siphon.AddMeter(TerminusTuning.BlastMeterRefundPoints);
                    break;
                }
                case 2:
                {
                    float radius = f1;
                    float stunDuration = f2;
                    bool crush = b1;
                    float sizeScale = TerminusSeethingRage.RangeScaleFactor(body);
                    TerminusFleeting.Apply(body, Mathf.Max(radius, TerminusTuning.FleetingRadius * sizeScale));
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
                    TerminusApoptosis.AddFromHit(body, TerminusTuning.SeethingRageHitGain * i1);
                    if (body.healthComponent && i1 > 0)
                    {
                        int healHits = Mathf.Min(i1, TerminusTuning.ShatterfallHealHitCap);
                        body.healthComponent.Heal(body.healthComponent.fullHealth *
                            TerminusTuning.ShatterfallHealFractionPerHit * healHits, default);
                    }
                    if (crush)
                    {
                        // The client owner cannot spawn server-only follow-ups.
                        float slamDamage = f3 > 0f
                            ? f3
                            : body.damage * TerminusTuning.ShatterfallDamageCoefficient;
                        TerminusShockwaveSequence.Spawn(body, position, slamDamage);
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
                case 5:
                {
                    GameObject victim = Util.FindNetworkObject(targetNetId);
                    if (victim)
                    {
                        DotController.InflictDot(victim, body.gameObject, null,
                            default(ProcChainMask), DotController.DotIndex.Blight,
                            TerminusTuning.DecimationBlightDuration,
                            TerminusTuning.DecimationBlightDamageMultiplier,
                            (uint)Mathf.Max(1, TerminusTuning.DecimationBlightMaxStacks));
                    }
                    break;
                }
            }
        }
    }
}
