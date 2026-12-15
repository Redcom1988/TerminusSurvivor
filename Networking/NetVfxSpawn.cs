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

        public NetVfxSpawn()
        {
        }

        public NetVfxSpawn(byte kind, byte variant, NetworkInstanceId bodyNetId,
            Vector3 position, Quaternion rotation, Vector3 scale)
        {
            this.kind = kind;
            this.variant = variant;
            this.bodyNetId = bodyNetId;
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
        }

        public void Serialize(NetworkWriter writer)
        {
            writer.Write(kind);
            writer.Write(variant);
            writer.Write(bodyNetId);
            writer.Write(position);
            writer.Write(rotation);
            writer.Write(scale);
        }

        public void Deserialize(NetworkReader reader)
        {
            kind = reader.ReadByte();
            variant = reader.ReadByte();
            bodyNetId = reader.ReadNetworkId();
            position = reader.ReadVector3();
            rotation = reader.ReadQuaternion();
            scale = reader.ReadVector3();
        }

        public void OnReceived()
        {
            bool server = NetworkServer.active;
            if (server)
            {
                // Server relays client-originated effects to all clients. The
                // originating client ignores it by comparing its local body netId.
                new NetVfxSpawn(kind, variant, bodyNetId, position, rotation, scale)
                    .Send(NetworkDestination.Clients);
            }
            else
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
                new NetVfxSpawn(kind, (byte)variant, identity.netId, position, rotation, scale)
                    .Send(NetworkDestination.Clients);
            }
            else if (body.hasAuthority)
            {
                new NetVfxSpawn(kind, (byte)variant, identity.netId, position, rotation, scale)
                    .Send(NetworkDestination.Server);
            }
        }
    }
}
