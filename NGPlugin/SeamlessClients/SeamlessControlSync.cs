using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.Replication;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using SeamlessClient;
using SeamlessClient.Messages;
using SeamlessClient.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using VRage.Collections;
using VRage.Game;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Replication;
using VRageMath;
using NGPlugin.SyncComponents.Players;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.SeamlessClients
{

    public class SeamlessControlSync : SyncBase
    {

        public static readonly Type ClientType = Type.GetType("VRage.Network.MyClient, Vrage");
        public static readonly Type MyCubeGridReplicable = Type.GetType("Sandbox.Game.Replication.MyCubeGridReplicable, Sandbox.Game");

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();


        private static FieldInfo m_clientStates;
        private static FieldInfo m_clientReplicables;
        private static FieldInfo m_replicables;
        private static FieldInfo playerGPS;

        private static MethodInfo ForeReplicate;

        private static List<ulong> seamlessClients = new List<ulong>();
        public const ushort SeamlessClientNetId = 2936;


        public override bool ShouldRun()
        {
            return true;
        }


        public override void Initialize()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.SeamlessWorldRequest, MessageReceived);
            PlayerEvents.playerJoined += PlayerEvents_playerJoined;
            PlayerEvents.playerLeft += PlayerEvents_playerLeft;
            MyAPIGateway.Multiplayer.RegisterSecureMessageHandler(SeamlessClientNetId, SeamlessClientMessage);
            base.Initialize();
        }

        public override void Patch(PatchManager patcher)
        {

            playerGPS = AccessTools.Field(typeof(MyGpsCollection), "m_playerGpss");
            m_clientStates = AccessTools.Field(typeof(MyReplicationServer), "m_clientStates");
            m_clientReplicables = AccessTools.Field(ClientType, "Replicables");
            m_replicables = AccessTools.Field(typeof(MyReplicationLayer), "m_replicables");

            ForeReplicate = AccessTools.Method(typeof(MyReplicationServer), "ForceReplicable", new Type[] { typeof(IMyReplicable), typeof(Endpoint) });

            base.Patch(patcher);
        }

        private void PlayerEvents_playerLeft(object sender, MyPlayer e)
        {
            //Remove when player leaves the game
            seamlessClients.Remove(e.Id.SteamId);
        }

        private void SeamlessClientMessage(ushort arg1, byte[] data, ulong fromClient, bool fromServer)
        {
            if (fromServer)
                return;

            ClientMessage msg = MessageUtils.Deserialize<ClientMessage>(data);
            if (msg == null)
            {
                log.Fatal($"Client {fromClient} send an invalid packet!");
                return;
            }

            if (msg.MessageType != ClientMessageType.FirstJoin)
                return;

            if (!MySession.Static.Players.TryGetIdentity(fromClient, out MyIdentity identity))
            {
                return;
            }




            if (seamlessClients.Contains(fromClient))
                return;

            if (string.IsNullOrEmpty(msg.PluginVersion))
                return;

            try
            {
                Version ClientVersion = new Version(msg.PluginVersion);

                if (ClientVersion >= Seamless.SeamlessVersion)
                {
                    RegisterSeamlessUser(fromClient);
                    Log.Info(identity.DisplayName + " has Up-To-Date Seamless Client. Version: " + ClientVersion.ToString(), Brushes.SpringGreen);




                    //if (player.Character != null)
                }

            }
            catch (Exception ex)
            {
                log.Fatal($"Client {fromClient} broke seamless msg! \n {ex.ToString()}");
            }
        }

        public override void Stop()
        {
            PlayerEvents.playerJoined -= PlayerEvents_playerJoined;
        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyReplicationLayer), "AddNetworkObjectServer")]
        public static bool AddNetworkObjectServer(IMyNetObject obj)
        {
            //This will generate a new network id


            return true;
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyReplicationLayer), "AddNetworkObject")]
        private static void AddNetworkObject(NetworkId networkID, IMyNetObject obj)
        {

        }




        private void MessageReceived(Msg Received)
        {
            /* Eventually needs to be req/rep
             * 
             * 
             */


            if (!Received.GetMessage(out TransferData msg))
                return;

            if (msg.WorldRequest.WorldData == null)
            {
                Log.Info(msg.WorldRequest.PlayerName + " requested world data for this server! (running seamless client)");
                msg.ServerName = MyMultiplayer.Static.HostName;
                msg.TargetServerId = MyMultiplayer.Static.ServerId;


                MyObjectBuilder_World worldData = MySession.Static.GetWorld(includeEntities: false, isClientRequest: true);
                worldData.Checkpoint.WorkshopId = null;
                worldData.Checkpoint.CharacterToolbar = null;
                worldData.Checkpoint.Settings.ScenarioEditMode = worldData.Checkpoint.Settings.ScenarioEditMode && !MySession.Static.LoadedAsMission;
                worldData.Checkpoint.ChatHistory = new List<MyObjectBuilder_ChatHistory>();
      

                //Need to wipe gps points. These arent the same as the current server
                worldData.Checkpoint.Gps.Dictionary.Clear();
                foreach (var Identity in worldData.Checkpoint.Identities)
                {
                    Identity.LastDeathPosition = null;
                }


                worldData.Clusters = new List<BoundingBoxD>();
                msg.WorldRequest.SerializeWorldData(worldData);

                
                RegisterSeamlessUser(msg.WorldRequest.PlayerID);
                Msg.CreateMessage(msg, (ushort)MessageType.SeamlessWorldRequest, Received.fromServer).Publish();

                MySession.Static.Players.TryGetIdentity(msg.WorldRequest.PlayerID, out MyIdentity playerIdentity);

            }
            else
            {
                Log.Info($"Received world request from destination server! Forwarding request to [{msg.WorldRequest.PlayerName}]");



                //May need to look into GPS attaching
                ClientMessage TransferMessage = new ClientMessage(ClientMessageType.TransferServer, Main.PluginVersion);
                msg.WorldRequest.GpsCollection = SaveGPSCollection(msg.WorldRequest.IdentityID);
                TransferMessage.SerializeData(msg);
                MyAPIGateway.Multiplayer.SendMessageTo(Seamless.SeamlessClientNetId, MessageUtils.Serialize(TransferMessage), msg.WorldRequest.PlayerID, true);
            }



        }




        public static bool IsPlayerRunningSeamlessClient(ulong steamID)
        {
            return seamlessClients.Contains(steamID);
        }

        public static bool ForceReplication(MyPlayer.PlayerId playerID, MyIdentity Identity, List<long> Entities)
        {


            var MyNetworkClient = Sandbox.Game.Multiplayer.Sync.Clients.AddClient(playerID.SteamId, Identity.DisplayName);
            var endpoint = new Endpoint(playerID.SteamId, 0);

            MyClientState state = Activator.CreateInstance(MyPerGameSettings.ClientStateType) as MyClientState;
            MyReplicationServer serverLayer = MyMultiplayer.Static.ReplicationLayer as MyReplicationServer;
            serverLayer.AddClient(endpoint, state);

            MyReplicablesBase allReplicables = (MyReplicablesBase)m_replicables.GetValue(MyMultiplayer.ReplicationLayer);
            var replicationServer = (MyReplicationServer)MyMultiplayer.ReplicationLayer;
            IDictionary clientDataDict = (IDictionary)m_clientStates.GetValue(replicationServer);





            object clientData;
            try
            {
                clientData = clientDataDict[endpoint];



                allReplicables.IterateRoots(delegate (IMyReplicable replicable)
                {
                    if (replicable is MyEntityReplicableBaseEvent<MyCubeGrid> grid && Entities.Contains(grid.EntityId))
                    {

                        Log.Info($"Replicable: Ready: {replicable.IsReadyForReplication} - Valid {replicable.IsValid} ");
                        ForeReplicate.Invoke(serverLayer, new object[] { replicable, endpoint });
                    }

                });




                //Get list of all client replicables
                MyConcurrentDictionary<IMyReplicable, MyReplicableClientData> clientReplicables = (MyConcurrentDictionary<IMyReplicable, MyReplicableClientData>)m_clientReplicables.GetValue(clientData);
                var replicableList = new List<IMyReplicable>(clientReplicables.Count);
                foreach (var pair in clientReplicables)
                    replicableList.Add(pair.Key);

                foreach (var replicable in replicableList)
                {
                }

            }
            catch
            {
                Log.Fatal("Client doesnt exist!");
                return false;
            }




            return true;

        }

        public List<IMyReplicable> ListOfClientReplicables(ulong SteamId)
        {
            //Get replicationList

            var endpoint = new Endpoint(SteamId, 0);
            var replicationServer = (MyReplicationServer)MyMultiplayer.ReplicationLayer;
            IDictionary clientDataDict = (IDictionary)m_clientStates.GetValue(replicationServer);


            object clientData;
            try
            {
                clientData = clientDataDict[endpoint];

                MyConcurrentDictionary<IMyReplicable, MyReplicableClientData> clientReplicables = (MyConcurrentDictionary<IMyReplicable, MyReplicableClientData>)m_clientReplicables.GetValue(clientData);
                var replicableList = new List<IMyReplicable>(clientReplicables.Count);
                foreach (var pair in clientReplicables)
                    replicableList.Add(pair.Key);

                return replicableList;

            }
            catch (Exception ex)
            {
                log.Fatal(ex.ToString());
            }

            return new List<IMyReplicable>();
        }

        private void PlayerEvents_playerJoined(object sender, Sandbox.Game.World.MyPlayer e)
        {
            /*  If Player Joined, ask client if they are running seamless
             * 
             */


            ClientMessage seamlessAsk = new ClientMessage(ClientMessageType.FirstJoin, Main.PluginVersion);
            MyAPIGateway.Multiplayer.SendMessageTo(Seamless.SeamlessClientNetId, MessageUtils.Serialize(seamlessAsk), e.Id.SteamId);
        }

        public static void RegisterSeamlessUser(ulong steamID)
        {
            if (!seamlessClients.Contains(steamID))
                seamlessClients.Add(steamID);
        }

        public override void Update60()
        {
            try
            {

                /*  Every Second send clients all online players and their server
                 * 
                 * 
                 */

                ClientMessage updatePlayers = new ClientMessage(ClientMessageType.OnlinePlayers, Main.PluginVersion);


                SeamlessClient.Messages.OnlinePlayerData data = new SeamlessClient.Messages.OnlinePlayerData();
                data.currentServerID = RegionHandler.ThisServer.ServerID;
                data.OnlineServers = OnlineServerSync.GetSeamlessData();

                updatePlayers.MessageData = NexusAPI.Utilities.NetUtils.Serialize(data);

                MyAPIGateway.Multiplayer.SendMessageToOthers(SeamlessClientNetId, NexusAPI.Utilities.NetUtils.Serialize(updatePlayers), true);

            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }

        }

        private static MyObjectBuilder_Gps SaveGPSCollection(long identity)
        {

            if (playerGPS == null)
            {
                Log.Fatal("playerGPS is null in SeamlessController!");
                return null;
            }

            MyObjectBuilder_Gps value = MyObjectBuilderSerializer.CreateNewObject<MyObjectBuilder_Gps>();
            value.Entries = new List<MyObjectBuilder_Gps.Entry>();
            Dictionary<long, Dictionary<int, MyGps>> list = (Dictionary<long, Dictionary<int, MyGps>>)playerGPS.GetValue(MySession.Static.Gpss);
            foreach (KeyValuePair<long, Dictionary<int, MyGps>> item in list)
            {
                if (item.Key != identity)
                    continue;

                foreach (KeyValuePair<int, MyGps> item2 in item.Value)
                {
                    if (!item2.Value.IsLocal && (!MySession.Static.IsServer || item2.Value.EntityId == 0L || MyEntities.GetEntityById(item2.Value.EntityId) != null))
                    {
                        value.Entries.Add(MySession.Static.Gpss.GetObjectBuilderEntry(item2.Value));
                    }
                }

                break;
            }

            return value;
        }
    }
}
