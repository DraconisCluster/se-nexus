using NGController.Services;
using NGController.SQL.Tables;
using NexusAPI.Messages;
using NexusAPI.Networking;
using System.Threading.Tasks;
using NLog;
using NGController.SQL;

namespace NGController.SyncComponents
{
    public class PlayerTransportSync : ControllerServiceAPI
    {
        private static Logger log = LogManager.GetCurrentClassLogger();
        private ControllerSQLService _SQLService;


        public PlayerTransportSync(ControllerSQLService SQLService) 
        {
            this._SQLService = SQLService;
        }

        public override void StartNetworking()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.PlayerTransport, ReceivedPlayerTransport);
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.GetPlayerData, ProcessMessage);
        }
        private void ReceivedPlayerTransport(Msg Received)
        {
            if (!Received.GetMessage(out PlayerSectorMessage msg) || !_SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            int totalCount = 0;
            using (sql)
            {
                foreach (PlayerDef player in msg.AllPlayers)
                {
                    IdentityTable row = sql.IdentityTables.Find(player.SteamID);
                    if (row == null)
                    {
                        log.Error($"Failed to find identitytable for user {player.SteamID}");
                        continue;
                    }

                    row.PreviousServer = row.LastServer;
                    row.LastServer = player.TargetServerID;
                    row.TotalTransfers++;

                    totalCount++;
                }

                sql.SaveChanges();
            }

            log.Info($"Saved {totalCount} players in the table!");
        }

        private async Task<bool> ProcessMessage(Msg Received)
        {
            if(!Received.GetMessage(out PlayerSectorMessage msg))
                return false;



            if (!_SQLService.TryOpenConnection(out SqlConnection sql))
            {
                log.Error("Unable to find playerdata due to missing database connection!");
                return false;
            }
                


            using (sql)
            {

                foreach (PlayerDef player in msg.AllPlayers)
                {
                    IdentityTable row = sql.IdentityTables.Find(player.SteamID);
                    if (row == null)
                    {
                        log.Error($"Failed to find identitytable for user {player.SteamID}");
                        continue;
                    }

                    log.Info($"{player.PlayerName} - LastServer [{row.LastServer}] - PreviousServer [{player.PreviousServerID}]");
                    player.PreviousServerID = row.PreviousServer;
                    player.LastServerID = row.LastServer;
                }
            }

            log.Info("Got Player Data");
            Received.UpdateMessageData(msg);

            return true;
        }


    }
}
