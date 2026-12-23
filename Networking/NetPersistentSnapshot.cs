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
    /// Server -> clients snapshot of saved per-run state when a new body
    /// spawns. Buff stacks already sync during play, but a fresh client body
    /// would otherwise start with zero Apoptosis/charges and a full Siphon
    /// meter until the next buff update.
    /// </summary>
    public class NetPersistentSnapshot : INetMessage
    {
        NetworkInstanceId bodyNetId;
        float apoptosis;
        float calamityProgress;
        float abyssalEnergy;

        public NetPersistentSnapshot()
        {
        }

        NetPersistentSnapshot(NetworkInstanceId bodyNetId, float apoptosis,
            float calamityProgress, float abyssalEnergy)
        {
            this.bodyNetId = bodyNetId;
            this.apoptosis = apoptosis;
            this.calamityProgress = calamityProgress;
            this.abyssalEnergy = abyssalEnergy;
        }

        public void Serialize(NetworkWriter writer)
        {
            writer.Write(bodyNetId);
            writer.Write(apoptosis);
            writer.Write(calamityProgress);
            writer.Write(abyssalEnergy);
        }

        public void Deserialize(NetworkReader reader)
        {
            bodyNetId = reader.ReadNetworkId();
            apoptosis = reader.ReadSingle();
            calamityProgress = reader.ReadSingle();
            abyssalEnergy = reader.ReadSingle();
        }

        public void OnReceived()
        {
            if (NetworkServer.active)
                return;
            GameObject bodyObject = Util.FindNetworkObject(bodyNetId);
            CharacterBody body = bodyObject ? bodyObject.GetComponent<CharacterBody>() : null;
            if (!body)
                return;
            TerminusApoptosis apoptosisComponent = body.GetComponent<TerminusApoptosis>();
            if (apoptosisComponent)
                apoptosisComponent.ApplyClientSnapshot(apoptosis);
            TerminusCalamityCharge charges = body.GetComponent<TerminusCalamityCharge>();
            if (charges)
                charges.ApplyClientSnapshot(calamityProgress);
            TerminusAbyssalEnergyMeter siphon = body.GetComponent<TerminusAbyssalEnergyMeter>();
            if (siphon)
                siphon.ApplyClientSnapshot(abyssalEnergy);
        }

        internal static void Send(CharacterBody body)
        {
            if (!NetworkServer.active || !body)
                return;
            TerminusPersistentState state = TerminusPersistentState.Find(body);
            NetworkIdentity identity = body.GetComponent<NetworkIdentity>();
            if (!state || !identity)
                return;
            new NetPersistentSnapshot(identity.netId, state.apoptosis,
                state.calamityProgress, state.abyssalEnergy).Send(NetworkDestination.Clients);
        }
    }
}
