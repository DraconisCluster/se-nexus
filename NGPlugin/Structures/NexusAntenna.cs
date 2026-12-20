using NGPlugin.BoundarySystem;
using NGPlugin.Messages;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Gui;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Sandbox.ModAPI.Ingame;
using SpaceEngineers.Game.Entities.Blocks;
using SpaceEngineers.Game.EntityComponents.Blocks;
using System;
using System.Collections.Generic;
using System.Threading;
using VRage.Game.ModAPI;
using VRage.GameServices;
using VRage.Utils;
using VRageMath;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.Structures
{
    public class NexusAntenna : IEqualityComparer<NexusAntenna>
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private HashSet<long> m_messageTargetsIds = new HashSet<long>();
        private MyLaserAntenna Antenna { get; }
        public long EntityId { get; }
        public long GridId => Antenna?.CubeGrid?.EntityId ?? 0;

        public Vector3D Position => Antenna?.PositionComp?.GetPosition() ?? Vector3D.Zero;



        public NexusAntenna(MyLaserAntenna antenna)
        {
            Antenna = antenna ?? throw new ArgumentNullException(nameof(antenna), "Antenna cannot be null.");
            EntityId = antenna.EntityId;
        }


        private bool AntennaIsValid(out byte ServerIdTarget)
        {
            ServerIdTarget = 0;
            if (Antenna == null || !Antenna.IsWorking || !Antenna.IsFunctional)
            {
                return false;
            }


            //Check to see if the transmitting antenna is functional and that the destination sector is valid
            if (!RegionHandler.TryGetSmallestSector(Antenna.TargetCoords, out var SmallestNode))
                return false;



            if (SmallestNode.Data.OnServerID == RegionHandler.ThisServer.ServerID)
            {
                //The antenna is targeting the same server, no need to transmit
                Log.Info("Antenna target is on the same server, skipping transmission.");
                return false;
            }

            OnlineServerSync onlineSync = SyncBase.GetSync<OnlineServerSync>();

            //Check if the server is online
            if (!onlineSync.TryGetOnlineServer(SmallestNode.Data.OnServerID, out _))
            {
                Log.Warn($"Target server {SmallestNode.Data.OnServerID} is offline. Cannot transmit message.");
                return false;
            }

            ServerIdTarget = SmallestNode.Data.OnServerID;
            return true;
        }

        public void TransmitMessage(string message, ChatMessageCustomData customData, BroadcastTarget target)
        {
            if (!AntennaIsValid(out var TargetServerID))
                return;


            LaserAntennaMsg newMsg = new LaserAntennaMsg()
            {
                ControllerName = "AntennaBroadcast",
                FromEntityId = Antenna.EntityId,
                Message = message,
                AuthorName = customData.AuthorName,
                SenderID = customData.SenderId,
                TextColor = customData.TextColor,
                target = target,
                SenderOwnerID = Antenna.OwnerId, //Owner of the antenna sending the message? Or the owner of chat broadcaster component?
                OriginServerId = RegionHandler.ThisServer.ServerID,
                SenderPosition = Antenna.PositionComp.GetPosition(),
                TargetPosition = Antenna.TargetCoords
            };

            //Send message to the target server
            newMsg.SendMessage(TargetServerID);

        }

        public void TransmitSignal(MySignalSenderEntityComponent signalSender, int ChannelID)
        {
            if (!AntennaIsValid(out var TargetServerID))
                return;


            LaserAntennaMsg newMsg = new LaserAntennaMsg()
            {
                ControllerName = "AntennaBroadcast",
                FromEntityId = Antenna.EntityId,
                IsSignalMessage = true, //This is a signal message
                ChannelId = ChannelID,
                SenderOwnerID = Antenna.OwnerId, //Owner of the antenna sending the message? Or the owner of chat broadcaster component?
                OriginServerId = RegionHandler.ThisServer.ServerID,
                SenderPosition = Antenna.PositionComp.GetPosition(),
                TargetPosition = Antenna.TargetCoords
            };

            //Send message to the target server
            newMsg.SendMessage(TargetServerID);
        }


        public void ProcessMessage(LaserAntennaMsg msg)
        {

            if (msg.IsSignalMessage)
            {
                ReceiveSignal(msg);
            }
            else
            {
                ReceiveMessage(msg);
            }

        }





        public bool Equals(NexusAntenna x, NexusAntenna y)
        {
            if (x is null || y is null) return false;
            return x.EntityId == y.EntityId;
        }

        public int GetHashCode(NexusAntenna obj)
        {
            return obj.EntityId.GetHashCode();
        }





        private void ReceiveMessage(LaserAntennaMsg message)
        {
            m_messageTargetsIds.Clear();

            HashSet<MyDataReceiver> allReachableReceivers = MyAntennaSystem.Static.GetAllReachableReceivers(Antenna, Antenna.OwnerId, null, checkBroadcasterRights: true);
            Vector3D vector3D = Vector3D.Zero;
            int num = int.MaxValue;

            if (allReachableReceivers.Count > 0)
            {
                foreach (MyDataReceiver item in allReachableReceivers)
                {
                    if (item.Entity is MyTerminalBlock myTerminalBlock)
                    {
                        TransmitMessageToCubeGrid(myTerminalBlock.CubeGrid, message);
                    }
                    else if (item.Entity is MyCharacter character)
                    {
                        TransmitMessageToCharacter(character, message);
                    }
                }
                return;
            }

            TransmitMessageToCubeGrid(Antenna.CubeGrid, message);

        }

        private void ReceiveSignal(LaserAntennaMsg message)
        {
            //Do we support relay of signals?

            HashSet<MyDataReceiver> allReachableReceivers = new HashSet<MyDataReceiver>();
            MyAntennaSystem.Static.GetAllReachableReceivers(Antenna, 0L, allReachableReceivers);

            HashSet<IMySignalReceiverEntityComponent> m_peers = new HashSet<IMySignalReceiverEntityComponent>();

            foreach (MyDataReceiver remoteReceiver in allReachableReceivers)
            {
                if (remoteReceiver.Entity.GetTopMostParent() is MyCubeGrid grid)
                {
                    MyAntennaSystem.GetCubeGridGroupSignalReceivers(grid, m_peers);
                }
            }

            if (Thread.CurrentThread != MyUtils.MainThread)
            {
                AsyncInvoke.InvokeAsync(() => {

                    long senderOwnerId = message.SenderOwnerID;
                    foreach (IMySignalReceiverEntityComponent peer in m_peers)
                    {
                        peer.Receive(senderOwnerId, message.ChannelId);
                    }

                });
            }
        }

        private void TransmitMessageToCubeGrid(MyCubeGrid receiverGrid, LaserAntennaMsg message)
        {
            ChatMessageCustomData customData = new ChatMessageCustomData()
            {
                AuthorName = message.AuthorName,
                SenderId = message.SenderID,
                TextColor = message.TextColor
            };
            if (receiverGrid != null && !m_messageTargetsIds.Contains(receiverGrid.EntityId))
            {
                m_messageTargetsIds.Add(receiverGrid.EntityId);
                if (receiverGrid.OccupiedBlocks.Count == 0)
                {
                    TransmitMessageToSubGrids();
                }
                TransmitMessageToOccupiedBlocks();
            }


            long GetControllingIdentityId(IMyControllableEntity controllableEntity)
            {
                long result = 0L;
                if (controllableEntity.ControllerInfo.Controller != null)
                {
                    result = controllableEntity.ControllerInfo.ControllingIdentityId;
                }
                else
                {
                    foreach (MyTurretControlBlock fatBlock in receiverGrid.GetFatBlocks<MyTurretControlBlock>())
                    {
                        if (fatBlock.ControllerInfo != null)
                        {
                            result = fatBlock.ControllerInfo.ControllingIdentityId;
                        }
                    }
                }
                return result;
            }
            void TransmitMessageToOccupiedBlocks()
            {
                foreach (MyCockpit occupiedBlock in receiverGrid.OccupiedBlocks)
                {
                    if (occupiedBlock.IsOccupied && occupiedBlock.Pilot.IsPlayer && occupiedBlock.ControllerInfo != null)
                    {
                        long num = GetControllingIdentityId(occupiedBlock);
                        if (IsValidTarget(num, message.SenderOwnerID, message.target))
                        {
                            if (MyMultiplayer.Static != null)
                            {
                                MyMultiplayer.Static.SendChatMessage(message.Message, ChatChannel.BroadcastController, num, customData);
                            }
                            else
                            {
                                MyHud.Chat.ShowMessageColoredSP(message.Message, ChatChannel.BroadcastController, num, customData);
                            }
                            m_messageTargetsIds.Add(num);
                        }
                    }
                }
            }
            void TransmitMessageToSubGrids()
            {
                foreach (MyCubeGrid connectedGrid in receiverGrid.GetConnectedGrids(GridLinkTypeEnum.Mechanical))
                {
                    if (connectedGrid != receiverGrid)
                    {
                        TransmitMessageToCubeGrid(connectedGrid, message);
                    }
                }
            }
        }

        private void TransmitMessageToCharacter(MyCharacter character, LaserAntennaMsg message)
        {
            ChatMessageCustomData customData = new ChatMessageCustomData()
            {
                AuthorName = message.AuthorName,
                SenderId = message.SenderID,
                TextColor = message.TextColor
            };


            long playerIdentityId = character.GetPlayerIdentityId();
            if (IsValidTarget(playerIdentityId, message.SenderOwnerID, message.target))
            {
                if (MyMultiplayer.Static != null)
                {
                    MyMultiplayer.Static.SendChatMessage(message.Message, ChatChannel.BroadcastController, playerIdentityId, customData);
                }
                else
                {
                    MyHud.Chat.ShowMessageColoredSP(message.Message, ChatChannel.BroadcastController, playerIdentityId, customData);
                }
                m_messageTargetsIds.Add(playerIdentityId);
            }
        }

        private bool IsValidTarget(long targetEntityId, long OwnerID, BroadcastTarget target)
        {
            if (m_messageTargetsIds.Contains(targetEntityId))
            {
                return false;
            }

            return target switch
            {
                BroadcastTarget.Owner => OwnerID == targetEntityId,
                BroadcastTarget.Faction => MySession.Static.Factions.GetPlayerFaction(OwnerID)?.IsMember(targetEntityId) ?? false,
                BroadcastTarget.Everyone => true,
                _ => false,
            };
        }

    }
}
