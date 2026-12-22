using NGController.Services;
using NGController.SQL.Tables;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Utilities;
using NLog;
using System;
using System.Threading.Tasks;
using NGController.Logging;
using NGController.SQL;
using static NexusAPI.Messages.PlayerMetadataMessage;

namespace NGController.SyncComponents
{
    public class PlayerMetaData : ControllerServiceAPI
    {
        private static readonly Logger log = LogManager.GetCurrentClassLogger();
        private ControllerSQLService SQLService { get; set; }

        public PlayerMetaData(ControllerSQLService SQLService)
        {
            this.SQLService = SQLService;
        }

        public override void StartNetworking()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.SavePlayerMetaData, messageReceived);
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.RequestPlayerMetaData, processRequest);
        }


        private async Task<bool> processRequest(Msg Received)
        {
            if (!Received.GetMessage(out PlayerMetadataMessage msg) || !SQLService.TryOpenConnection(out SqlConnection sql))
                return false;

            using (sql)
            {
                IdentityTable found = sql.IdentityTables.Find(msg.SteamID);

                if (found == null)
                {
                    return false;
                }


                log.Info($"Found {found.DisplayName} SQL entry! {found.PlayerData?.Length}", LogColor.DeepSkyBlue);



                try
                {
                    //Only for binary data that is dynamic (GPS points, colors slots etc)
                    SQLPlayerData data = NetUtils.Deserialize<SQLPlayerData>(found.PlayerData);
                    if (msg.OnCluster != 0 && data.TryGetData(msg.OnCluster, out PlayerBinaryData msgData))
                    {
                        msg.ApplyBinaryData(msgData);
                    }

                    //Fixed data
                    msg.PlayerAdminSettings = found.AdminSettings;
                    msg.CreativeToolsEnabled = found.CreativeToolsEnabled;
                        
                }
                catch (Exception ex)
                {
                    log.Fatal(ex);
                }




                found.LastLoginTime = DateTime.UtcNow;
                found.LastLogoutTime = DateTime.UtcNow;
                found.OnServer = Received.fromServer;



                sql.SaveChanges();
                Received.UpdateMessageData(msg);
                return true;
            }
        }

        private void messageReceived(Msg Received)
        {
            //Try to save meta data into SQL database
            //Need to rework this to put it into a DB save queue

            if (!Received.GetMessage(out PlayerMetadataMessage msg) || !SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            using (sql)
            {
                IdentityTable found = sql.IdentityTables.Find(msg.SteamID);
                if (found == null)
                    return;

                log.Info($"Found DB table for player {found.DisplayName} - {Received.Data.Length}");
                SQLPlayerData data = new SQLPlayerData();
                try
                {
                    if (found.PlayerData != null)
                        data = NetUtils.Deserialize<SQLPlayerData>(found.PlayerData);
                }
                catch (Exception ex)
                {
                    log.Fatal(ex);

                }
                finally
                {
                    data.SetData(msg.GetBinarySQLData());
                    found.PlayerData = NetUtils.Serialize(data);
                }


                found.OnServer = Received.fromServer;
                found.AdminSettings = msg.PlayerAdminSettings;
                found.CreativeToolsEnabled = msg.CreativeToolsEnabled;



                //If server crashes, we wont get this message, so player time is lost.
                if (found.LastLogoutTime > found.LastLoginTime)
                    found.PlayTime += DateTime.UtcNow - found.LastLogoutTime;

                found.LastLogoutTime = DateTime.UtcNow;
                sql.SaveChanges();

            }

            log.Info($"Successfully saved updated changes");
        }



    }
}
