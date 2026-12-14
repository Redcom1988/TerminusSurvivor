using R2API;
using RoR2;
using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace TerminusSurvivor.Modules
{
    // Only the body/state-machine helpers are needed. The Terminus body starts
    // from the Commando placeholder, so no asset bundle plumbing lives here.
    internal static class Prefabs
    {
        static readonly FieldInfo NetworkStateMachinesField = typeof(NetworkStateMachine).GetField(
            "stateMachines", BindingFlags.Instance | BindingFlags.NonPublic);

        #region body setup
        public static GameObject CloneCharacterBody(string nameToClone, string newName)
        {
            GameObject clonedBody = RoR2.LegacyResourcesAPI.Load<GameObject>(
                "Prefabs/CharacterBodies/" + nameToClone + "Body");
            if (!clonedBody)
            {
                Log.Error(nameToClone + " Body to clone is not a valid body, character creation failed");
                return null;
            }

            GameObject newBodyPrefab = PrefabAPI.InstantiateClone(clonedBody, newName);

            for (int i = newBodyPrefab.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(newBodyPrefab.transform.GetChild(i).gameObject);
            }

            return newBodyPrefab;
        }
        #endregion body setup

        #region entity state machines
        static EntityStateMachine[] GetNetworkStateMachines(NetworkStateMachine networkMachine)
        {
            if (!networkMachine)
                return Array.Empty<EntityStateMachine>();
            if (NetworkStateMachinesField == null)
                throw new InvalidOperationException("NetworkStateMachine.stateMachines was not found.");
            return (EntityStateMachine[])NetworkStateMachinesField.GetValue(networkMachine) ?? Array.Empty<EntityStateMachine>();
        }

        static void SetNetworkStateMachines(NetworkStateMachine networkMachine, EntityStateMachine[] machines)
        {
            if (!networkMachine)
                return;
            if (NetworkStateMachinesField == null)
                throw new InvalidOperationException("NetworkStateMachine.stateMachines was not found.");
            NetworkStateMachinesField.SetValue(networkMachine, machines);
        }

        public static void ClearEntityStateMachines(GameObject bodyPrefab)
        {
            EntityStateMachine[] machines = bodyPrefab.GetComponents<EntityStateMachine>();

            for (int i = machines.Length - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(machines[i]);
            }

            NetworkStateMachine networkMachine = bodyPrefab.GetComponent<NetworkStateMachine>();
            SetNetworkStateMachines(networkMachine, Array.Empty<EntityStateMachine>());

            CharacterDeathBehavior deathBehavior = bodyPrefab.GetComponent<CharacterDeathBehavior>();
            if (deathBehavior)
            {
                deathBehavior.idleStateMachine = Array.Empty<EntityStateMachine>();
            }

            SetStateOnHurt setStateOnHurt = bodyPrefab.GetComponent<SetStateOnHurt>();
            if (setStateOnHurt)
            {
                setStateOnHurt.idleStateMachine = Array.Empty<EntityStateMachine>();
            }

            CharacterBody body = bodyPrefab.GetComponent<CharacterBody>();
            if (body)
            {
                body.vehicleIdleStateMachine = Array.Empty<EntityStateMachine>();
            }
        }

        public static EntityStateMachine AddEntityStateMachine(GameObject prefab, string machineName, Type mainStateType = null, Type initalStateType = null, bool addToHurt = true, bool addToDeath = true)
        {
            EntityStateMachine entityStateMachine = EntityStateMachine.FindByCustomName(prefab, machineName);
            if (entityStateMachine == null)
            {
                entityStateMachine = prefab.AddComponent<EntityStateMachine>();
            }
            else
            {
                Log.Message($"An Entity State Machine already exists with the name {machineName}. replacing.");
            }

            entityStateMachine.customName = machineName;

            if (mainStateType == null)
            {
                mainStateType = typeof(EntityStates.Idle);
            }
            entityStateMachine.mainStateType = new EntityStates.SerializableEntityStateType(mainStateType);

            if (initalStateType == null)
            {
                initalStateType = typeof(EntityStates.Idle);
            }
            entityStateMachine.initialStateType = new EntityStates.SerializableEntityStateType(initalStateType);

            NetworkStateMachine networkMachine = prefab.GetComponent<NetworkStateMachine>();
            if (networkMachine)
            {
                EntityStateMachine[] machines = GetNetworkStateMachines(networkMachine);
                SetNetworkStateMachines(networkMachine, machines.Append(entityStateMachine).ToArray());
            }

            CharacterDeathBehavior deathBehavior = prefab.GetComponent<CharacterDeathBehavior>();
            if (deathBehavior && addToDeath)
            {
                deathBehavior.idleStateMachine = deathBehavior.idleStateMachine.Append(entityStateMachine).ToArray();
            }

            SetStateOnHurt setStateOnHurt = prefab.GetComponent<SetStateOnHurt>();
            if (setStateOnHurt && addToHurt)
            {
                setStateOnHurt.idleStateMachine = setStateOnHurt.idleStateMachine.Append(entityStateMachine).ToArray();
            }

            CharacterBody body = prefab.GetComponent<CharacterBody>();
            if (body)
            {
                body.vehicleIdleStateMachine = body.vehicleIdleStateMachine.Append(entityStateMachine).ToArray();
            }

            return entityStateMachine;
        }

        public static EntityStateMachine AddMainEntityStateMachine(GameObject bodyPrefab, string machineName = "Body", Type mainStateType = null, Type initalStateType = null)
        {
            EntityStateMachine entityStateMachine = EntityStateMachine.FindByCustomName(bodyPrefab, machineName);
            if (entityStateMachine == null)
            {
                entityStateMachine = bodyPrefab.AddComponent<EntityStateMachine>();
            }
            else
            {
                Log.Message($"An Entity State Machine already exists with the name {machineName}. replacing.");
            }

            entityStateMachine.customName = machineName;

            if (mainStateType == null)
            {
                mainStateType = typeof(EntityStates.GenericCharacterMain);
            }
            entityStateMachine.mainStateType = new EntityStates.SerializableEntityStateType(mainStateType);

            if (initalStateType == null)
            {
                initalStateType = typeof(EntityStates.SpawnTeleporterState);
            }
            entityStateMachine.initialStateType = new EntityStates.SerializableEntityStateType(initalStateType);

            NetworkStateMachine networkMachine = bodyPrefab.GetComponent<NetworkStateMachine>();
            if (networkMachine)
            {
                EntityStateMachine[] machines = GetNetworkStateMachines(networkMachine);
                SetNetworkStateMachines(networkMachine, machines.Append(entityStateMachine).ToArray());
            }

            CharacterDeathBehavior deathBehavior = bodyPrefab.GetComponent<CharacterDeathBehavior>();
            if (deathBehavior)
            {
                deathBehavior.deathStateMachine = entityStateMachine;
            }

            SetStateOnHurt setStateOnHurt = bodyPrefab.GetComponent<SetStateOnHurt>();
            if (setStateOnHurt)
            {
                setStateOnHurt.targetStateMachine = entityStateMachine;
            }

            return entityStateMachine;
        }
        #endregion

        #region master
        public static GameObject CloneDopplegangerMaster(GameObject bodyPrefab, string masterName, string masterToCopy)
        {
            GameObject newMaster = PrefabAPI.InstantiateClone(RoR2.LegacyResourcesAPI.Load<GameObject>("Prefabs/CharacterMasters/" + masterToCopy + "MonsterMaster"), masterName, true);
            newMaster.GetComponent<CharacterMaster>().bodyPrefab = bodyPrefab;

            Modules.Content.AddMasterPrefab(newMaster);
            return newMaster;
        }
        #endregion master
    }
}
