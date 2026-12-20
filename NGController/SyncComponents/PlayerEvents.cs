using NGController.Services;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using System;
using NGController.SQL.Tables;
using System.Threading.Tasks;
using NLog;
using NGController.SQL;
using NGController.Discord;

namespace NGController.SyncComponents
{
    public class PlayerEvents : ControllerServiceAPI
    {
        private static Logger log = LogManager.GetCurrentClassLogger();
        private ControllerSQLService SQLService { get; set; }
        private DiscordService DiscordService { get; set; }
        private readonly ControllerConfigService _configs;

        public PlayerEvents(ControllerSQLService SQLService, DiscordService discord, ControllerConfigService configs)
        {
            _configs = configs;
            this.SQLService = SQLService;
            DiscordService = discord;
        }

        public override void StartNetworking()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.JoinEvent, ReceivedJoinEvent);
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.PlayerLeftEvent, RecivedLeaveEvent);
            NetRequestReply.TrySubscribe(DirectMsgType.LobbyRedirect, LobbyRedirect);
        }

        public async Task<bool> LobbyRedirect(Msg Received)
        {
            if (!Received.GetMessage(out LobbySyncMessage msg))
                return false;

            if (_configs.MainConfigs.StayInLobbyWhenJoining)
            {
                // A zero destination tells existing lobby plugins to leave the player in the lobby.
                // Only change the reply; preserve the remembered server in the database.
                foreach (PlayerData player in msg.Data)
                    player.LastServerID = 0;

                Received.UpdateMessageData(msg);
                return true;
            }

            if (!SQLService.TryOpenConnection(out SqlConnection sql))
                return false;

            using (sql)
            {
                foreach (PlayerData player in msg.Data)
                {
                    IdentityTable foundPlayer = sql.IdentityTables.Find(player.SteamID);
                    if (foundPlayer == null)
                    {
                        log.Info($"Failed to find player {player.SteamID} in the SQL database");
                        continue;
                    }

                    player.LastServerID = foundPlayer.LastServer;
                }
            }


            Received.UpdateMessageData(msg);
            return true;
        }


        public void ReceivedJoinEvent(Msg Received)
        {
            if (!Received.GetMessage<PlayerJoinedMessage>(out PlayerJoinedMessage msg))
                return;

            log.Info($"Player {msg.DisplayName} joined game!");
            ProcessData(msg, Received.fromServer);

            if (!_configs.DiscordConfigs.EnablePlayerJoinLeaveMessages)
                return;

            ulong discordChannel = 0;
            foreach (var server in _configs.MainConfigs.ConfiguredServers)
            {
                if (server.ServerID == Received.fromServer)
                {
                    discordChannel = server.DiscordGlobalChatID;
                    break;
                }
            }

            if (discordChannel == 0)
                return;

            var dmsg = new DiscordAPIMessage();
            dmsg.ChannelID = discordChannel;
            dmsg.Message = $"{msg.DisplayName} Has Joined The Server!";

            DiscordService.msgSystem.AddMessageToQueue(dmsg);
        }

        private void RecivedLeaveEvent(Msg Received)
        {
            if (!Received.GetMessage<PlayerLeftMessage>(out PlayerLeftMessage msg))
                return;

            log.Info($"Player {msg.DisplayName} left game!");

            if (!_configs.DiscordConfigs.EnablePlayerJoinLeaveMessages)
                return;

            ulong discordChannel = 0;
            foreach (var server in _configs.MainConfigs.ConfiguredServers)
            {
                if (server.ServerID == Received.fromServer)
                {
                    discordChannel = server.DiscordGlobalChatID;
                    break;
                }
            }

            if (discordChannel == 0)
                return;

            var dmsg = new DiscordAPIMessage();
            dmsg.ChannelID = discordChannel;
            dmsg.Message = $"{msg.DisplayName} Has Left The Server!";

            DiscordService.msgSystem.AddMessageToQueue(dmsg);
        }


        private void ProcessData(PlayerJoinedMessage msg, byte fromServer)
        {
            if (!SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            try
            {
                using (sql)
                {
                    IdentityTable foundIdentity = sql.IdentityTables.Find(msg.SteamID);


                    if (foundIdentity != null)
                        return;


                    DateTime JoinDate = DateTime.SpecifyKind(msg.JoinDate, DateTimeKind.Utc);
                    DateTime Now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);

                    IdentityTable identity = new IdentityTable();
                    identity.SteamID = msg.SteamID;
                    identity.IdentityId = msg.Identity;
                    identity.DiscordID = 0;
                    identity.LastLogoutTime = JoinDate;
                    identity.DateJoined = JoinDate;
                    identity.LastLoginTime = JoinDate;
                    identity.OnServer = fromServer;
                    identity.PreviousServer = fromServer;
                    identity.LastServer = fromServer;
                    identity.PlayTime = TimeSpan.Zero;
                    identity.DisplayName = msg.DisplayName;
                    identity.LastLoginTime = Now;
                    identity.LastLogoutTime = Now;
                    identity.TotalTransfers = 0;


                    log.Info($"Completed adding player into SQL {identity.IdentityId} - {msg.SteamID}");
                    sql.IdentityTables.Add(identity);



                    sql.SaveChanges();
                }


            }
            catch (Exception ex)
            {
                log.Fatal(ex);
            }
        }


    }
}
