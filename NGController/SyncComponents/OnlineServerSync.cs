using NGController.Configs;
using NGController.Services;
using NexusAPI.Networking;
using NexusAPI.Structures;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Timers;
using NLog;
using NexusAPI.Messages;
using NGController.Models;
using NexusAPI.Utilities;

namespace NGController.SyncComponents
{
    public class OnlineServerSync : ControllerServiceAPI
    {
        private readonly Timer heartbeatTimer = new Timer(1000);
        
        private static Logger log = LogManager.GetCurrentClassLogger();
        private ConcurrentQueue<OnlineServerModel> incomingServerQueue = new ConcurrentQueue<OnlineServerModel>();

        // Owned here; the dashboard view model shows this same collection. Only changed by the platform
        // timer below, which in the WPF app runs on the UI thread, and always under _serversLock.
        public ObservableCollection<OnlineServerModel> onlineServers { get; } = new ObservableCollection<OnlineServerModel>();
        private readonly object _serversLock = new object();
        public List<ulong> OnlinePlayers { get; private set; } = new List<ulong>();
        private readonly ControllerConfigService _localConfigs;
        private readonly DiscordService _discord;
        private readonly IControllerPlatform _platform;

        public OnlineServerSync(ControllerConfigService localConfigs, DiscordService discord, IControllerPlatform platform)
        {
            _platform = platform;
            _localConfigs = localConfigs;
            _discord = discord;
        }

        public override void StartNetworking()
        {
            heartbeatTimer.Elapsed += HeartbeatTimer_Elapsed;
            heartbeatTimer.AutoReset = false;
            heartbeatTimer.Start();

            _platform.StartTimer(TimeSpan.FromSeconds(1), Timer_Tick);

            log.Info("Starting HeartBeatSync!");
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.HeartBeatRequest, HeartBeatRequest);
        }

        private void Timer_Tick()
        {
            lock (_serversLock)
                CompareServerChanges();

        }

        private void HeartbeatTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            //Send Request


           

            HeartBeatRequest req = new HeartBeatRequest();
            req.sentTime = DateTime.UtcNow;
            lock (_serversLock)
            {
                req.onlineServers = onlineServers.Select(x => x.Serializable).ToList();
                req.allOnlinePlayers = GetCombinedPlayers();
            }
            req.Publish(MessageType.HeartBeatRequest, 0);

            UpdateStatus();

            heartbeatTimer.Start();
        }

        private void UpdateStatus()
        {
            _discord.SetOnlineServerStatus(OnlinePlayers.Count, onlineServers.Count, _localConfigs.MainConfigs.ConfiguredServers.Count);
        }

        private void CompareServerChanges()
        {

            
            /* Queue to Latest List */
            List<OnlineServerModel> serverUpdates = new List<OnlineServerModel>();
            while(incomingServerQueue.TryDequeue(out OnlineServerModel newModel))
            {
                int index = serverUpdates.IndexOf(newModel);
                if (index != -1)
                    serverUpdates[index] = newModel;
                else
                    serverUpdates.Add(newModel);
            }
            
                


            /* Remove any not matching */
            for (int i = onlineServers.Count-1; i >= 0; i--)
            {
                if (!serverUpdates.Contains(onlineServers[i]))
                {
                    if (onlineServers[i].MissedScans > 2)
                        onlineServers.RemoveAt(i);
                    else
                        onlineServers[i].MissedScans++;
                }
            }

            /* Add or update */
            if (serverUpdates.Count != 0)
            {
                foreach (var update in serverUpdates)
                {
                    if (onlineServers.TryFind(x => x.ServerId == update.ServerId, out OnlineServerModel ExistingModel))
                    {
                        ExistingModel.update(update);
                    }
                    else
                    {
                        onlineServers.Add(update);
                    }
                }
            }


            




        }

        private List<ulong> GetCombinedPlayers()
        {


            OnlinePlayers = new List<ulong>();

            foreach (var server in onlineServers)
            {
                if (server.onlinePlayers == null)
                    continue;


                foreach (var player in server.onlinePlayers)
                    if (!OnlinePlayers.Contains(player))
                        OnlinePlayers.Add(player);

            }

            return OnlinePlayers;
        }

        public void HeartBeatRequest(Msg msg)
        {

            if (msg.fromServer == 1)
                return;


            if (!msg.GetMessage(out OnlineServer data))
                return;


            var received = DateTime.UtcNow;

            //Enqueue latest server ping
            OnlineServerModel serverModel = new OnlineServerModel(data);
            serverModel.ServerId = msg.fromServer;
            serverModel.receivedTime = received;
            incomingServerQueue.Enqueue(serverModel);
           
        }


        public string GetOnlineServers()
        {
            /*
            StringBuilder b = new StringBuilder();
            foreach (var server in onlineServers)
            {
                b.AppendLine($"{server.displayName} [{server.status}] Players {server.onlinePlayersCount}");
            }

            return b.ToString();
            */

            return null;
        }

        public bool TryGetFirstSyncedServer(out Server server)
        {

            server = null;

            /*
            var servermodel = onlineServers.FirstOrDefault(x => (x.serverType == ServerType.SyncedSectored && x.status == OnlineServer.ServerStatus.Running));
            if (servermodel == null)
                return false;

            server = _localConfigs.MainConfigs.ConfiguredServers.FirstOrDefault(x => x.ServerID == servermodel.ServerId);
            return server != null;
            */

            return false;
        }
    }
}
