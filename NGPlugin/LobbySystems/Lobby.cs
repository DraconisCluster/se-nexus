using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NGPlugin.BoundarySystem;
using NGPlugin.Config;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Engine.Physics;
using Sandbox.Game;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Media;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.LobbySystems
{
    public class Lobby : SyncBase
    {
        private static Dictionary<ulong, int> OnlinePlayerTickCounter = new Dictionary<ulong, int>();
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static int Threshold = 60;


        private readonly OnlineServerSync onlineSync;

        private readonly Configs config;

        public Lobby(OnlineServerSync onlineSync, Configs config)
        {
            this.config = config;
            this.onlineSync = onlineSync;
        }

        private readonly Timer PlayerLobbyWatcher = new Timer(750);

        public override bool ShouldRun()
        {
            return RegionHandler.IsLobby;
        }

        public override void Initialize()
        {
            PlayerLobbyWatcher.Elapsed += PlayerLobbyWatcher_Elapsed;
            PlayerLobbyWatcher.AutoReset = false;
            PlayerLobbyWatcher.Start();
            //Only run if lobby

        }

        public override void Started()
        {
            if (!RegionHandler.IsLobby)
                return;


            if (config.DisableCharacterCollisions)
            {
                try
                {
                    Log.Info("Disabling collision layer between characters!", Brushes.SpringGreen);
                    MyPhysics.SingleWorld?.DisableCollisionsBetween(18, 18);
                }
                catch
                {
                    Log.Warn("Physics stuff crashed. (Players wont be able to walk through each-other)");
                }
            }

        }

        private void ProcessLobbyReply(LobbySyncMessage msg)
        {

            foreach (var Player in msg.Data)
            {

                if (!OnlinePlayerTickCounter.ContainsKey(Player.SteamID))
                    continue;


                if (Player.LastServerID == RegionHandler.ThisServer.ServerID || Player.LastServerID == 0)
                {
                    //Provide lobby popup
                    continue;
                }


                string response = string.Empty;


                if (!onlineSync.TryJoin(Player.LastServerID, Player.SteamID, out OnlineServerSync.FailedJoinMessage reason))
                {
                    if (!RegionHandler.TryGetServer(Player.LastServerID, out ServerAPI target))
                    {
                        response = $"Failed to find server {Player.LastServerID} to join. Is it still configured?";
                        PlayerData Data = new PlayerData(Player.SteamID, Player.PlayerName);
                        MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary(response), Player.SteamID);
                    }
                    else
                    {


                        //Only shows if we are over the threshold and we are greater than 10
                        if (OnlinePlayerTickCounter[Player.SteamID] < Threshold && OnlinePlayerTickCounter[Player.SteamID] != 8)
                            continue;



                        switch (reason)
                        {
                            case OnlineServerSync.FailedJoinMessage.ServerIsFull:
                                response = $"{target.Name} is full! Reserve slot is required or wait till slot opens!";
                                MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary(response), Player.SteamID);
                                break;

                            case OnlineServerSync.FailedJoinMessage.Whitelisted:
                                response = $"{target.Name} is Whitelisted!";
                                MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary(response), Player.SteamID);
                                break;


                            case OnlineServerSync.FailedJoinMessage.ServerOffline:
                                response = $"{target.Name} is Offline/Restarting! Please wait in lobby!";
                                MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary(response), Player.SteamID);
                                break;

                            default:
                                response = $"Unable to provide reason for failed to join server!";
                                MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary(response), Player.SteamID);
                                break;
                        }

                    }


                    OnlinePlayerTickCounter[Player.SteamID] = 10;
                }
                else
                {
                    if (OnlinePlayerTickCounter.TryGetValue(Player.SteamID, out int Value))
                    {
                        if (Value < 0)
                            continue;

                        //Basically need to check if they just joined or not
                        bool IgnoreCountDown = false;
                        if (Value < 8)
                            IgnoreCountDown = true;

                        //Reset Counter. Give them 20 seconds to join the server before we start warning them again
                        OnlinePlayerTickCounter[Player.SteamID] = -20;
                        var DirectTask = new Task(() => PlayerDirectTask(Player, IgnoreCountDown));
                        DirectTask.Start();

                        long PlayerID = MySession.Static.Players.TryGetIdentityId(Player.SteamID);

                        MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary("Transfering Server!"), Player.SteamID);
                    } else
                    {
                        MyAPIGateway.Multiplayer.SendMessageTo(2939, MyAPIGateway.Utilities.SerializeToBinary(""), Player.SteamID);
                    }



                }




            }








        }


        private async void PlayerDirectTask(PlayerData Player, bool IgnoreCountDown)
        {
            try
            {

                Log.Info($"Starting lobby re-direct for {Player.PlayerName} [{Player.SteamID}] to ID {Player.LastServerID}", Brushes.Coral);
                long PlayerID = MySession.Static.Players.TryGetIdentityId(Player.SteamID);

                if (!IgnoreCountDown)
                {
                    for (int i = 3; i > 0; i--)
                    {
                        string Warning = $"[Auto-Directing in {i}]";
                        MyVisualScriptLogicProvider.ShowNotification(Warning, 1000, "Debug", PlayerID);
                        await Task.Delay(1000);
                    }
                }
                else
                {
                    await Task.Delay(1000);
                    string Warning = $"[Auto-Redirecting!]";
                    MyVisualScriptLogicProvider.ShowNotification(Warning, 1000, "Debug", PlayerID);
                }

                PlayerTransportSync.SendPlayerTo(Player.SteamID, Player.LastServerID, true, false);

                //Player is leaving lobby. Clear their character
                await GameUtils.ClearSavedCharacters(PlayerID);
                

            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }


            return;
        }

        private async void PlayerLobbyWatcher_Elapsed(object sender, ElapsedEventArgs e)
        {
            try
            {

                var t = lobbyUpdate();

                if (t != null)
                {
                    LobbySyncMessage result = await t;
                    if (result != null)
                        ProcessLobbyReply(result);
                }

            }catch(Exception ex)
            {
                log.Fatal(ex);
            }

            PlayerLobbyWatcher.Start();
        }

        private Task<LobbySyncMessage> lobbyUpdate()
        {
            try
            {
                List<PlayerData> OnlinePlayers = new List<PlayerData>();
                List<ulong> LocalOnlineCheck = new List<ulong>();
                List<MyPlayer> ServerPlayers = MySession.Static.Players.GetAllRealPlayers().ToList();

                if (ServerPlayers.Count == 0)
                {
                    OnlinePlayerTickCounter.Clear();
                }


                foreach (MyPlayer Player in ServerPlayers)
                {
                    LocalOnlineCheck.Add(Player.Id.SteamId);

                    UpdateDictionaries(Player.Id.SteamId);
                    PlayerData Data = new PlayerData(Player.Id.SteamId, Player.DisplayName);
                    OnlinePlayers.Add(Data);
                }


                var itemsToRemove = OnlinePlayerTickCounter.Where(f => !LocalOnlineCheck.Contains(f.Key)).ToArray();
                foreach (var item in itemsToRemove)
                    OnlinePlayerTickCounter.Remove(item.Key);

                if (OnlinePlayers.Count != 0)
                {
                    LobbySyncMessage Message = new LobbySyncMessage(OnlinePlayers);
                    return Message.DirectSendToController(DirectMsgType.LobbyRedirect, OnReply);
                }
                    

               
            }
            catch (Exception e)
            {
                Log.Error(e);
            }

            return null;
        }

        private LobbySyncMessage OnReply(Msg Received, bool success)
        {
            if (!success || !Received.GetMessage(out LobbySyncMessage msg))
                return null;



            return msg;
        }

        private void UpdateDictionaries(ulong key)
        {
            //Will request server update on first join and when timer is zero
            if (OnlinePlayerTickCounter.ContainsKey(key))
            {

                OnlinePlayerTickCounter[key] += 1;

            }
            else
            {

                OnlinePlayerTickCounter.Add(key, 0);
            }
        }

        public override void Stop()
        {
            PlayerLobbyWatcher.Stop();
            OnlinePlayerTickCounter.Clear();
            base.Stop();
        }
    }
}
