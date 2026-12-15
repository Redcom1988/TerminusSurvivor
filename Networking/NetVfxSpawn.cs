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
    /// Relays local-only attached effects (axe swing, muzzle flash, Siphon layers)
    /// to the other clients. Direct Instantiate effects are not replicated by RoR2.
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

        public NetVfxSpawn()
        {
        }

        public NetVfxSpawn(byte kind, byte variant, NetworkInstanceId bodyNetId,
            Vector3 position, Quaternion rotation, Vector3 scale, bool fromServer)
        {
            this.kind = kind;
            this.variant = variant;
            this.bodyNetId = bodyNetId;
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
            this.fromServer = fromServer;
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
        }

        public void OnReceived()
        {
            // R2API invokes OnReceived locally on the sender when Send() runs.
            // Only relay messages that came from a client to the server.
            if (NetworkServer.active && !fromServer)
            {
                new NetVfxSpawn(kind, variant, bodyNetId, position, rotation, scale, true)
                    .Send(NetworkDestination.Clients);
                return;
            }
            if (!NetworkServer.active)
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
                // to remote clients; do not relay this message again in OnReceived.
                new NetVfxSpawn(kind, (byte)variant, identity.netId, position, rotation, scale, true)
                    .Send(NetworkDestination.Clients);
            }
            else if (body.hasAuthority)
            {
                new NetVfxSpawn(kind, (byte)variant, identity.netId, position, rotation, scale, false)
                    .Send(NetworkDestination.Server);
            }
        }
    }
}
