using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Messages;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using SpaceEngineers.Game.EntityComponents.Blocks;
using System;
using System.Collections.Generic;
using System.Reflection;
using Torch.Managers.PatchManager;
using VRage.Game.Entity;
using VRage.GameServices;
using VRage.Utils;
using VRageMath;
using NGPlugin.Structures;

namespace NGPlugin.SyncComponents.Chat
{
    public class LaserAntennaSync : SyncBase
    {
        // OnEntityCreate fires from parallel world-load threads, and ReceivedMsg runs on the network thread. Guard all access.
        private static readonly object AntennaLock = new object();
        private static readonly Dictionary<long, List<NexusAntenna>> RegisteredAntennas = new Dictionary<long, List<NexusAntenna>>();
        private static readonly MyStringHash AntennaSubType = MyStringHash.GetOrCompute("NexusLaserAntenna");
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private PatchManager _patchManager;

        private static FieldInfo m_ownerIdField;
        private static FieldInfo m_isOwnerOnline;

        private static MethodInfo TransmitMessageToCubeGrids;
        private static MethodInfo TransmitMessageToCharacters;

        private const float ToleranceDistance = 10; // Tolerance distance in meters

        public LaserAntennaSync()
        {
            Log.Info("LaserAntennaSync initialized.");

            MyEntities.OnEntityCreate += MyEntities_OnEntityCreate;
            MyEntities.OnEntityDelete += MyEntities_OnEntityDelete;
        }

        private void MyEntities_OnEntityDelete(MyEntity entity)
        {
            try
            {
                if (!(entity is MyLaserAntenna panel) || panel.CubeGrid == null || panel.BlockDefinition.Id.SubtypeId != AntennaSubType)
                    return;

                long gridId = panel.CubeGrid.EntityId;
                lock (AntennaLock)
                {
                    if (RegisteredAntennas.TryGetValue(gridId, out var antennas))
                    {
                        antennas.RemoveAll(a => a.EntityId == panel.EntityId);
                        if (antennas.Count == 0)
                        {
                            RegisteredAntennas.Remove(gridId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to unregister Nexus laser antenna.");
            }
        }

        private void MyEntities_OnEntityCreate(MyEntity entity)
        {
            // Never let an exception escape here: it aborts entity init and fails the whole world load.
            try
            {
                if (!(entity is MyLaserAntenna panel) || panel.CubeGrid == null || panel.BlockDefinition.Id.SubtypeId != AntennaSubType)
                    return;

                long gridId = panel.CubeGrid.EntityId;
                lock (AntennaLock)
                {
                    // Check if the grid already has a list of antennas
                    if (!RegisteredAntennas.TryGetValue(gridId, out var antennas))
                    {
                        antennas = new List<NexusAntenna>();
                        RegisteredAntennas[gridId] = antennas;
                    }

                    if (!antennas.Exists(a => a.EntityId == panel.EntityId))
                        antennas.Add(new NexusAntenna(panel));
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to register Nexus laser antenna.");
            }
        }

        public override void Stop()
        {
            MyEntities.OnEntityCreate -= MyEntities_OnEntityCreate;
            MyEntities.OnEntityDelete -= MyEntities_OnEntityDelete;
        }

        public override bool ShouldRun()
        {
            return RegionHandler.isSectored;
        }

        public override void Patch(PatchManager patcher)
        {
            _patchManager = patcher ?? throw new ArgumentNullException(nameof(patcher), "PatchManager cannot be null.");

            m_ownerIdField = AccessTools.Field(typeof(MyChatBroadcastEntityComponent), "m_ownerId");
            m_isOwnerOnline = AccessTools.Field(typeof(MyChatBroadcastEntityComponent), "m_isOwnerOnline");

            //Get MethodInfos for private methods
            TransmitMessageToCubeGrids = AccessTools.Method(typeof(MyChatBroadcastEntityComponent), "TransmitMessageToCubeGrid");
            TransmitMessageToCharacters = AccessTools.Method(typeof(MyChatBroadcastEntityComponent), "TransmitMessageToCharacter");

            base.Patch(patcher);
        }

        public override void Loaded()
        {

            var method = AccessTools.Method(typeof(MyLaserAntenna), "DoConnectTo");


            _patchManager.GetPattern(method).Prefixes.Add(AccessTools.Method(typeof(LaserAntennaSync), nameof(DoConnectToPrefix)));



            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.NexusLaserAntenna, ReceivedMsg);
            base.Loaded();
        }

        private void ReceivedMsg(Msg Received)
        {

            if (!Received.GetMessage(out LaserAntennaMsg msg))
                return;


            //Get the target antenna based on the target position
            if (!TryGetTargetAntenna(msg.TargetPosition, out var antenna))
            {
                if(Main.Config.debugMode)
                    Log.Warn($"No Nexus Antenna found near {msg.TargetPosition} for incoming broadcast message from {msg.SenderID}");

                return;
            }


            antenna.ProcessMessage(msg);
        }

        




        [PatchPrefix]
        [PatchAttribute(typeof(MyChatBroadcastEntityComponent), "TransmitMessageOverAntenna", new Type[] { typeof(string), typeof(ChatMessageCustomData) })]

        private static bool TransmitMessageOverAntenna_Prefix(MyChatBroadcastEntityComponent __instance, string message, ChatMessageCustomData customData)
        {
            if (__instance == null || __instance.Entity == null || __instance.Entity.MarkedForClose || __instance.Entity.InScene == false)
            {
                Log.Error("MyChatBroadcastEntityComponent or Entity is null in OnTransmitMessage_Prefix.");
                return false;
            }



            //Maybe check built by to allow npcs to broadcast to everyone?
            if (!Main.Config.EnableChatBroadcasterChannelEveryone && __instance.BroadcastTarget == Sandbox.ModAPI.Ingame.BroadcastTarget.Everyone)
            {
                return false; // Prevent sending messages to Everyone if the config is disabled
            }

           

            //Check to see if we are transmitting the message to other servers
            MyCubeGrid grid = (__instance.Entity as MyTerminalBlock).CubeGrid;
            if(TryGetGridNexusAntennas(grid, out var antennas))
            {
                foreach (var antenna in antennas)
                {
                    antenna.TransmitMessage(message, customData,  __instance.BroadcastTarget);
                }
            }


            //Continue with original logic from here
            return true;
        }



        [PatchPostfix]
        [PatchAttribute(typeof(MySignalSenderEntityComponent), "SendSignal")]

        private static void SendSignal_Prefix(MySignalSenderEntityComponent __instance, int? channelId)
        {
            //The channelid is not what you would expect?? it comes in weird like the origin method modifies it. However i can get the channelprovider and get the signal directly

            if (__instance == null || __instance.Entity == null || __instance.Entity.MarkedForClose || __instance.Entity.InScene == false)
            {
                Log.Error("MySignalSenderEntityComponent or Entity is null in OnTransmitMessage_Prefix.");
                return;
            }


            if (!__instance.Entity.Components.TryGet<IMySignalChannelProvider>(out var component))
            {
                return;
            }
            
            var testchannelId = component.Channel;

            

            //Check to see if we are allowed to transmit the message to other servers
            if (!Main.Config.EnableActionRelaySync)
                return;


            //Check to see if we are transmitting the message to other servers
            MyCubeGrid grid = (__instance.Entity as MyTerminalBlock).CubeGrid;
            if (TryGetGridNexusAntennas(grid, out var antennas))
            {
                foreach (var antenna in antennas)
                {
                    antenna.TransmitSignal(__instance, testchannelId);
                }
            }
        }



        private static bool TryGetGridNexusAntennas(MyCubeGrid grid, out List<NexusAntenna> antennas)
        {
            antennas = null;
            if (grid == null || grid.CubeBlocks == null)
            {
                Log.Error("Grid or CubeBlocks is null in GetGridNexusAntennas.");
                return false;
            }

            lock (AntennaLock)
            {
                if (RegisteredAntennas.TryGetValue(grid.EntityId, out var registered) && registered.Count != 0)
                {
                    // Snapshot so callers can iterate outside the lock
                    antennas = new List<NexusAntenna>(registered);
                    return true;
                }
            }

            return false;
        }


        public static bool DoConnectToPrefix(ref MyLaserAntenna __instance, long DestId, Vector3D? targetCoords, string name)
        {
            
            if (__instance == null || DestId == null)
            {
                Log.Error("MyLaserAntenna or target is null in DoConnectToPrefix.");
                return true;
            }
            // Add your custom logic here
            Log.Info($"Connecting {__instance.EntityId} to {DestId} @ {targetCoords} @{name} ");
            return true; // Return true to continue with the original method execution
        }



        private bool TryGetTargetAntenna(Vector3D targetCoords, out NexusAntenna targetAntenna)
        {

            lock (AntennaLock)
            {
                foreach (var antennaList in RegisteredAntennas.Values)
                {
                    foreach (var antenna in antennaList)
                    {
                        if (Vector3D.Distance(antenna.Position, targetCoords) < ToleranceDistance) //tolerance
                        {
                            targetAntenna = antenna;
                            return true;
                        }
                    }
                }
            }

            targetAntenna = null;
            return false;
        }

    }
}
