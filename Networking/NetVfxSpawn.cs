using R2API.Networking;
using R2API.Networking.Interfaces;
using RoR2;
using TerminusSurvivor.Components;
using TerminusSurvivor.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace TerminusSurvivor.Networking
{
    /// <summary>
    /// Relays local-only effects and one-shot events to the other machines.
    /// Kinds: 0 axe swing VFX, 1 muzzle flash + blast fire sound, 2 Siphon layer,
    /// 3 client Reanimate visual start, 4 axe impact sound, 5 Shatterfall impact
    /// sound, 6 Siphon charge sound, 7 Calamity Blast impact sound, 8 Siphon
    /// Parry success flag + charge sound.
    /// Direct Instantiate effects and local Wwise sounds are not replicated by RoR2.
    /// </summary>
    public class NetVfxSpawn : INetMessage
    {
        byte kind;
        byte variant;
        NetworkInstanceId bodyNetId;
        Vector3 position;
        Quaternion rotation;
        Vector3 scale;
        bool fromServer;
        bool hostOriginated;

        public NetVfxSpawn()
        {
        }

        public NetVfxSpawn(byte kind, byte variant, NetworkInstanceId bodyNetId,
            Vector3 position, Quaternion rotation, Vector3 scale, bool fromServer,
            bool hostOriginated = false)
        {
            this.kind = kind;
            this.variant = variant;
            this.bodyNetId = bodyNetId;
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
            this.fromServer = fromServer;
            this.hostOriginated = hostOriginated;
        }

        public void Serialize(NetworkWriter writer)
        {
            writer.Write(kind);
            writer.Write(variant);
            writer.Write(bodyNetId);
            writer.Write(position);
            writer.Write(rotation);
            writer.Write(scale);
            writer.Write(fromServer);
            writer.Write(hostOriginated);
        }

        public void Deserialize(NetworkReader reader)
        {
            kind = reader.ReadByte();
            variant = reader.ReadByte();
            bodyNetId = reader.ReadNetworkId();
            position = reader.ReadVector3();
            rotation = reader.ReadQuaternion();
            scale = reader.ReadVector3();
            fromServer = reader.ReadBoolean();
            hostOriginated = reader.ReadBoolean();
        }

        public void OnReceived()
        {
            // R2API invokes OnReceived locally on the sender when Send() runs.
            // Only relay messages that came from a client to the server.
            if (NetworkServer.active && !fromServer)
            {
                GameObject senderObject = Util.FindNetworkObject(bodyNetId);
                CharacterBody senderBody = senderObject ? senderObject.GetComponent<CharacterBody>() : null;
                TerminusApoptosis reanimating = senderBody ? senderBody.GetComponent<TerminusApoptosis>() : null;
                if (reanimating && reanimating.IsReanimating)
                    return;
                new NetVfxSpawn(kind, variant, bodyNetId, position, rotation, scale, true, false)
                    .Send(NetworkDestination.Clients);
                return;
            }
            // Owner-originated effects and sounds already played locally on
            // the sender. Server-originated events (Reanimate, Siphon charge)
            // must also run on the owner client.
            bool ownerAlreadyPlayed = kind == 0 || kind == 1 || kind == 2 ||
                kind == 4 || kind == 5 || kind == 7;
            if (NetworkServer.active && hostOriginated && ownerAlreadyPlayed)
            {
                // The host already played its own event before sending it.
                // Client-relayed events have hostOriginated = false and still run.
                return;
            }
            // A server-originated event (hostOriginated) was played locally
            // only on the host, not on the owner client, so the owner must play
            // its relayed copy. Client-originated relays still skip the owner.
            if (!NetworkServer.active && ownerAlreadyPlayed && !hostOriginated)
            {
                LocalUser localUser = LocalUserManager.GetFirstLocalUser();
                CharacterBody localBody = localUser != null ? localUser.cachedBody : null;
                if (localBody)
                {
                    NetworkIdentity localIdentity = localBody.GetComponent<NetworkIdentity>();
                    if (localIdentity && localIdentity.netId == bodyNetId)
                        return;
                }
            }

            GameObject bodyObject = Util.FindNetworkObject(bodyNetId);
            CharacterBody body = bodyObject ? bodyObject.GetComponent<CharacterBody>() : null;
            if (!body)
                return;

            switch (kind)
            {
                case 0:
                {
                    Transform root = body.modelLocator && body.modelLocator.modelBaseTransform
                        ? body.modelLocator.modelBaseTransform
                        : body.gameObject.transform;
                    TerminusEffects.SpawnFollowing(TerminusEffects.AxeSwingVariant(variant),
                        root, position, rotation, scale);
                    break;
                }
                case 1:
                {
                    Transform muzzle = TerminusModelAnimator.FindBone(body, "l_finger1");
                    if (muzzle)
                        TerminusEffects.SpawnAttached(TerminusEffects.MuzzleFlash, muzzle,
                            Vector3.zero, Quaternion.identity);
                    TerminusSounds.PlayCalamityFire(body, muzzle ? muzzle.position : body.corePosition,
                        Mathf.Max(1, (int)variant));
                    break;
                }
                case 2:
                {
                    TerminusSiphonAnchor anchor = body.GetComponent<TerminusSiphonAnchor>();
                    Transform parent = anchor ? anchor.Anchor : null;
                    if (!parent)
                        parent = TerminusModelAnimator.FindBone(body, "l_hand");
                    if (!parent && body.modelLocator)
                        parent = body.modelLocator.modelTransform;
                    if (!parent)
                        return;
                    GameObject instance = TerminusEffects.SpawnAttached(
                        TerminusEffects.SiphonVariant(variant), parent,
                        Vector3.zero, Quaternion.identity, scale.x);
                    if (instance)
                        UnityEngine.Object.Destroy(instance, 2.2f);
                    break;
                }
                case 3:
                {
                    TerminusApoptosis apoptosis = body.GetComponent<TerminusApoptosis>();
                    if (apoptosis)
                        apoptosis.BeginClientReanimate();
                    break;
                }
                case 4:
                    TerminusSounds.PlayAxeImpact(body, position);
                    break;
                case 5:
                    TerminusSounds.PlayShatterfallImpact(body, position, scale.x);
                    break;
                case 6:
                    TerminusSounds.PlaySiphonCharge(body, position);
                    break;
                case 7:
                    TerminusSounds.PlayCalamityImpact(body, position, Mathf.Max(1, (int)variant));
                    break;
                case 8:
                {
                    EntityStateMachine special = EntityStateMachine.FindByCustomName(body.gameObject, "Special");
                    TerminusSurvivor.SkillStates.SiphonParry parry = special
                        ? special.state as TerminusSurvivor.SkillStates.SiphonParry : null;
                    if (parry != null)
                        parry.NotifyParried();
                    TerminusSounds.PlaySiphonCharge(body, position);
                    break;
                }
            }
        }

        internal static void Send(CharacterBody body, byte kind, int variant,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (!body)
                return;
            NetworkIdentity identity = body.GetComponent<NetworkIdentity>();
            if (!identity)
                return;
            if (NetworkServer.active)
            {
                // Send(Clients) runs OnReceived once locally on the host and sends
                // to remote clients. hostOriginated lets the host skip its own
                // already-played visual/sound events without skipping server events.
                new NetVfxSpawn(kind, (byte)variant, identity.netId, position, rotation, scale, true, true)
                    .Send(NetworkDestination.Clients);
            }
            else if (body.hasAuthority)
            {
                new NetVfxSpawn(kind, (byte)variant, identity.netId, position, rotation, scale, false, false)
                    .Send(NetworkDestination.Server);
            }
        }
    }
}
