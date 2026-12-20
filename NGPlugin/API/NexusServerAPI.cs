using NexusAPI.Messages;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Messages;
using NGPlugin.Utilities;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using VRage;
using VRageMath;
using NGPlugin.Scripts;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.API
{
    public class NexusServerAPI : SyncBase
    {
        const long ModMessageId = 20240902;

        private readonly OnlineServerSync onlineSync;

        public NexusServerAPI(OnlineServerSync onlineSync)
        {
            this.onlineSync = onlineSync;
        }

        public void SendUpdatedData()
        {
            MyAPIGateway.Utilities.SendModMessage(ModMessageId, MyTuple.Create(GetNexusRegionData(), GetModApiMethod));
        }


        public override void Loaded()
        {
            SendUpdatedData();
        }


        private Func<object, object> GetModApiMethod(int method)
        {
            switch ((Methods)method)
            {
                case Methods.IsPlayerOnline:
                    return x => IsPlayerOnline((ulong)x);
                case Methods.GetTargetServer:
                    return x => GetTargetServer((Vector3D)x);
                case Methods.GetTargetSector:
                    return x => GetTargetSector((Vector3D)x);
                case Methods.IsServerOnline:
                    return x => IsServerOnline((byte)x);
                case Methods.SendModMsgToServer:
                    return x =>
                    {
                        var tuple = (MyTuple<byte[], long, byte>)x;
                        return SendModMsgToServer(tuple.Item1, tuple.Item2, tuple.Item3);
                    };
                case Methods.SendModMsgToAllServers:
                    return x =>
                    {
                        var tuple = (MyTuple<byte[], long>)x;
                        return SendModMsgToAllServers(tuple.Item1, tuple.Item2);
                    };
                case Methods.GetAllOnlineServers:
                    return x => GetAllOnlineServers();
                case Methods.GetAllOnlinePlayers:
                    return x => GetAllOnlinePlayers();
                case Methods.SendChatToDiscord:
                    return x =>
                    {
                        var tuple = (MyTuple<string, ulong, bool, string, string>)x;
                        SendChatToDiscord(tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4, tuple.Item5);
                        return null;
                    };
                case Methods.RemoteSpawnPadActivation:
                    return x =>
                    {
                        var tuple = (MyTuple<ulong, byte, string, string, string>)x;
                        return RemoteSpawnPadActivation(tuple.Item1, tuple.Item2, tuple.Item3, tuple.Item4, tuple.Item5);
                    };
                case Methods.GetServerStatus:
                    return x => GetServerStatus((byte)x);
                default:
                    return null;
            }
        }


        /// <summary>
        /// Simple bool check to see if server is running Nexus
        /// </summary>
        /// <returns></returns>
        public bool IsRunningNexus()
        {
            return true;
        }

        /// <summary>
        /// Checks to see if a specific player is online
        /// </summary>
        /// <param name="playerId"></param>
        /// <returns></returns>
        public bool IsPlayerOnline(ulong playerId)
        {
           return onlineSync.IsPlayerOnline(playerId);
        }


        private byte[] GetNexusRegionData()
        {
            //Get all Raw Nexus Region Data
            ServerDataMsgAPI serverDataMsgAPI = new ServerDataMsgAPI();
            serverDataMsgAPI.clusters = RegionHandler.clusterAPIs.Select(x => x.GetData()).ToList();
            serverDataMsgAPI.servers = RegionHandler.serverAPIs.Select(x => x.GetData()).ToList();
            serverDataMsgAPI.sectors = RegionHandler.sectorAPIs.Select(x => x.GetData()).ToList();
            serverDataMsgAPI.thisServerID = RegionHandler.ThisServer.ServerID;
            serverDataMsgAPI.thisClusterID = RegionHandler.ThisCluster?.ClusterID ?? 0;
            serverDataMsgAPI.gates = GateSync.OutboundGates.Select(x => x.GetData()).ToList();

            return NetUtils.Serialize(serverDataMsgAPI);
        }

        /// <summary>
        /// Gets target serverID of a position
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        public byte GetTargetServer(Vector3D position)
        {
            if(RegionHandler.TryGetSmallestSector(position, out TreeNode<SectorAPI> smallestNode))
            {
                return smallestNode.Data.OnServerID;
            }
            else
            {
                return 0;
            }
        }

        /// <summary>
        /// Gets the target sectorID of a position.
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        public int GetTargetSector(Vector3D position)
        {
            if (RegionHandler.TryGetSmallestSector(position, out TreeNode<SectorAPI> smallestNode))
            {
                return smallestNode.Data.SectorID;
            }
            else
            {
                return 0;
            }
        }
        /// <summary>
        /// Checks to see if the Target ServerID is online
        /// </summary>
        /// <param name="serverID"></param>
        /// <returns></returns>
        public bool IsServerOnline(byte serverID)
        {
            if(onlineSync.TryGetOnlineServer(serverID, out var onlineServer) && onlineServer.status == NexusAPI.Structures.ServerStatus.Running)
            {
                return true;
            }

            return false;
        }


        /// <summary>
        /// Send a specific Mod Message to a Target Nexus server
        /// </summary>
        /// <param name="data"></param>
        /// <param name="modChannelID"></param>
        /// <param name="targetServer"></param>
        /// <returns></returns>
        public bool SendModMsgToServer(byte[] data, long modChannelID, byte targetServer)
        {
            //Sanity checks for target server
            if (targetServer <= 1)
                return false;

            ModAPIMsg newMsg = new ModAPIMsg();
            newMsg.msgData = data;
            newMsg.targetModMessageID = modChannelID;
            newMsg.toServerID = targetServer;
            newMsg.fromServerID = RegionHandler.ThisServer.ServerID;

            newMsg.Publish(NexusAPI.Structures.MessageType.ModAPISync, newMsg.toServerID);
            return true;
        }

        /// <summary>
        /// Send a specific Mod Message to a ALL ONLINE nexus servers. =
        /// </summary>
        /// <param name="data"></param>
        /// <param name="modChannelID"></param>
        /// <returns></returns>
        public bool SendModMsgToAllServers(byte[] data, long modChannelID)
        {
            ModAPIMsg newMsg = new ModAPIMsg();
            newMsg.msgData = data;
            newMsg.targetModMessageID = modChannelID;
            newMsg.toServerID = 0;
            newMsg.fromServerID = RegionHandler.ThisServer.ServerID;

            newMsg.Publish(NexusAPI.Structures.MessageType.ModAPISync, 0);
            return true;
        }

        /// <summary>
        /// Gets a list of all online nexus servers tied to the controller
        /// </summary>
        /// <returns></returns>
        public List<byte> GetAllOnlineServers()
        {
            return onlineSync.GetAllOnlineServerIDs();
        }

        /// <summary>
        /// Gets a list of all online players across the nexus controller
        /// </summary>
        /// <returns></returns>
        public List<ulong> GetAllOnlinePlayers()
        {
            return onlineSync.GetAllOnlinePlayers();
        }

        /// <summary>
        /// Sends a message directly to discord.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="discordChannelID"></param>
        /// <param name="isEmbed"></param>
        /// <param name="EmbedTitle"></param>
        /// <param name="EmbedFooter"></param>
        public void SendChatToDiscord(string message, ulong discordChannelID, bool isEmbed = false, string EmbedTitle = "", string EmbedFooter = "")
        {
            if (discordChannelID == 0 || string.IsNullOrEmpty(message))
                return;

            ChatSyncMessage chatMsg = new ChatSyncMessage();
            chatMsg.Channel = 6; //ModAPI
            chatMsg.Text = message;
            chatMsg.IsEmbed = isEmbed;
            chatMsg.EmbedTitle = EmbedTitle;
            chatMsg.EmbedFooter = EmbedFooter;

            //Send message to controller
            chatMsg.Publish(NexusAPI.Structures.MessageType.ChatSync, 1);
        }



        /// <summary>
        /// Calls the spawn pad activation on and sends the user to the target server with the spawn request
        /// </summary>
        /// <param name="user"></param>
        /// <param name="targetServerID"></param>
        /// <param name="scriptName"></param>
        /// <param name="shipName"></param>
        /// <param name="CustomData"></param>
        /// <returns></returns>
        public bool RemoteSpawnPadActivation(ulong user, byte targetServerID, string scriptName, string shipName, string CustomData)
        {

            ScriptSpawnMessage Message = new ScriptSpawnMessage();
            Message.ToServerID = targetServerID;
            Message.PrefabName = shipName;
            Message.ScriptName = scriptName;
            Message.FromServerID = RegionHandler.ThisServer.ServerID;
            Message.ContainedPlayers = new List<ulong>() { user };
            Message.UsedPad = null;
            Message.PadCustomData = CustomData;

            return AsyncInvoke.InvokeSync(() => ScriptedSpawnSystem.LocalSpawnPad(Message));
        }

        /// <summary>
        /// Gets comprehensive status information for a specific server by ID.
        /// Returns: Tuple containing (isOnline, onlinePlayerCount, maxPlayers, simSpeed, displayName, serverId)
        /// </summary>
        /// <param name="serverId">The byte ID of the server</param>
        /// <returns>Tuple with server status info, or null if server not found</returns>
        public MyTuple<bool, int, int, float, string, byte> GetServerStatus(byte serverId)
        {

            if (onlineSync.TryGetOnlineServer(serverId, out var onlineServer))
            {
                var isOnline = onlineServer.status == NexusAPI.Structures.ServerStatus.Running;
                var displayName = string.IsNullOrWhiteSpace(onlineServer.displayName) ? $"Server {serverId}" : onlineServer.displayName;

                return MyTuple.Create(
                    isOnline,
                    (int)onlineServer.onlinePlayersCount,
                    (int)onlineServer.maxPlayers,
                    (float)onlineServer.simSpeed,
                    displayName,
                    serverId
                );
            }

            return MyTuple.Create(false, 0, 0, 0f, "Unknown", serverId);
        }

        private enum Methods
        {
            None = 0,
            IsPlayerOnline,
            GetTargetServer,
            GetTargetSector,
            IsServerOnline,
            SendModMsgToServer,
            SendModMsgToAllServers,
            GetAllOnlineServers,
            GetAllOnlinePlayers,
            SendChatToDiscord,
            SendChatToServers,
            RemoteSpawnPadActivation,
            GetServerStatus

        }
    }
}
