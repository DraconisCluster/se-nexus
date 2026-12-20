using NexusAPI.Attributes;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.Config;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Engine.Networking;
using Sandbox.Engine.Platform;
using Sandbox.Game.Entities;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using SeamlessClient.Messages;
using System.Collections.Generic;
using System.Linq;
using Torch.Managers.PatchManager;
using Torch.Server;
using OnlinePlayer = NexusAPI.Messages.OnlinePlayer;

namespace NGPlugin.SyncComponents.Servers
{
    public class OnlineServerSync : SyncBase
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        public static List<OnlineServer> onlineServers = new List<OnlineServer>();

        public static List<ulong> onlinePlayers = new List<ulong>();
        public static TorchServer TorchServer { get { return Main.ServerInstance; } }

        public enum FailedJoinMessage
        {
            ServerIsFull,
            Whitelisted,
            ServerOffline,
            Passed,
            ThisServerOffline
        }


        private readonly Configs config;

        public OnlineServerSync(Configs config)
        {
            this.config = config;
        }


        public override void Patch(PatchManager patcher)
        {
            
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.HeartBeatRequest, HeartBeatRequest);
        }

        public bool IsPlayerOnline(ulong PlayerId)
        {
            return onlinePlayers.Contains(PlayerId);
        }

        public bool TryGetServerDetails(byte ServerId, out OnlineServer onlineServer)
        {
            onlineServer = onlineServers.FirstOrDefault(x => x.ServerId == ServerId);
            return onlineServer != null;
        }

     

        public bool IsServerOnline(byte ServerID)
        {
            if (!onlineServers.Any(x => x.ServerId == ServerID))
                return false;

            return true;
        }


        public void HeartBeatRequest(Msg msg)
        {
            if (msg.fromServer != 1)
                return;


            if (!msg.GetMessage(out HeartBeatRequest req) || TorchServer == null)
                return;


            OnlineServer request = new OnlineServer();
            //Assign returned value
            onlineServers = req.onlineServers;
            onlinePlayers = req.allOnlinePlayers;

            
            SteamIntercept.updatePlayerCount(onlinePlayers.Count());


            request.ServerId = config.ServerID;
            request.sentTime = req.sentTime;
            request.displayName = RegionHandler.ThisServer?.Name;
            request.serverSyncType = RegionHandler.ThisServer.SectorType;

            if (MyGameService.GameServer.Running)
            {
                request.LobbyID = MyGameService.GameServer.ServerId;
            }

            


            request.status = (ServerStatus)((int)TorchServer.GameState);
            if (TorchServer.State == Torch.API.ServerState.Starting)
                request.status = ServerStatus.Loading;

            if(TorchServer.State == Torch.API.ServerState.Stopped && TorchServer.GameState == Torch.API.TorchGameState.Loaded)
                request.status = ServerStatus.Stopped;



            request.upTime = TorchServer.ElapsedPlayTime;
            request.onlinePlayersCount = (ushort)TorchServer.OnlinePlayers;
            request.gameVersion = TorchServer.GameVersion.ToString();
            request.torchVersion = TorchServer.TorchVersion.ToString();
            request.simSpeed = TorchServer.SimulationRatio;
            request.maxPlayers = 0;


            if (MySession.Static != null)
            {
                request.maxPlayers = (ushort)MySession.Static?.MaxPlayers;

                foreach(var player in MySession.Static?.Players.GetOnlinePlayers())
                {
                    if (player == null || player.Id.SteamId == Sync.MyId)
                        continue;


                    OnlinePlayer newOnlinePlayer = new OnlinePlayer(player.DisplayName, player.Id.SteamId, player.Identity.IdentityId, RegionHandler.ThisServer.ServerID);
                    request.Players.Add(newOnlinePlayer);
                    
                    request.onlinePlayers.Add(player.Id.SteamId);
                }



            }



            request.totalGrids = 0;
            if (MyCubeGridGroups.Static != null)
                request.totalGrids = MyCubeGridGroups.Static.Physical.Groups.Count;

            
            // TODO:

            


            request.Publish(MessageType.HeartBeatRequest, 1);

        }


        [PatchPrefix]
        [PatchAttribute(typeof(Game), "Exit")]
        public static void OnGameExit()
        {
            // On Game Exit, we need to send all players back to lobby
            if (RegionHandler.ThisServer.LobbyServerID == 0 || RegionHandler.IsLobby)
                return;

            PlayerTransportSync.SendAllToLobby();
        }

        public bool TryJoin(byte ServerID, ulong Player, out FailedJoinMessage Reason)
        {
            Reason = FailedJoinMessage.ServerOffline;
            if(ServerID <= 1)
                return false;

            return TryJoin(ServerID, new List<ulong>() { Player }, out Reason);
        }

        public bool TryJoin(byte ServerID, IEnumerable<ulong> Players, out FailedJoinMessage Reason)
        {
            Reason = FailedJoinMessage.ServerOffline;
            if(Main.isServerStopped || !MySession.Static.Ready)
                return false;


            //If we are trying to join the same server
            if (ServerID == RegionHandler.ThisServer.ServerID)
                return true;


            if (!TryGetOnlineServer(ServerID, out OnlineServer server))
            {
                Reason = FailedJoinMessage.ServerOffline;
                return false;
            }


            return true;

            if (server.onlinePlayers.Count() + 1 > server.maxPlayers)
            {
                Reason = FailedJoinMessage.ServerIsFull;
                return false;
            }

            return true;
        }

        public bool TryGetOnlineServer(byte serverID, out OnlineServer server)
        {

            foreach(var servers in onlineServers)
            {
            }

            if (!onlineServers.TryFind(x => x.ServerId == serverID, out server))
                return false;

     
            if (server.status == ServerStatus.Running)
                return true;

            return false;
        }

        public List<byte> GetAllOnlineServerIDs()
        {
            return onlineServers.Select(x => x.ServerId).ToList();
        }

        public List<ulong> GetAllOnlinePlayers()
        {
            return onlinePlayers;
        }

        public static List<OnlinePlayer> GetOnlinePlayerData()
        {
            List<OnlinePlayer> allPlayers = new List<OnlinePlayer>();
            onlineServers.ForEach(x => allPlayers.AddRange(x.Players));
            return allPlayers;
        }

        public static List<OnlineClientServer> GetSeamlessData()
        {


            List<OnlineClientServer> ClientServers = new List<OnlineClientServer>();
            foreach(var server in onlineServers)
            {
                OnlineClientServer newServer = new OnlineClientServer();

                newServer.ServerID = server.ServerId;
                newServer.ServerName = server.displayName;
                newServer.ServerRunning = true;



                foreach(var player in server.Players)
                {
                    SeamlessClient.Messages.OnlinePlayer seamlessPlayer = new SeamlessClient.Messages.OnlinePlayer();

                    seamlessPlayer.IdentityID = player.IdentityID;
                    seamlessPlayer.PlayerName = player.PlayerName;
                    seamlessPlayer.SteamID = player.SteamID;
                    seamlessPlayer.OnServer = player.OnServer;

                    newServer.Players.Add(seamlessPlayer);
                }



                ClientServers.Add(newServer);
            }

            return ClientServers;
        }

        public int GetAllOnlinePlayersOnOtherServers()
        {

            int players = 0;
            foreach(var server in onlineServers)
            {
                if (server.ServerId == RegionHandler.ThisServer.ServerID)
                    continue;


                players += server.onlinePlayers.Count();
            }

            return players;


        }

    }
}
