using NexusAPI.Networking;
using NexusAPI.Structures;
using NLog;
using System.Collections.Generic;
using System.Net;
using Torch.Mod.Messages;
using Torch.Mod;
using NexusAPI.Messages;
using Sandbox.Game.World;
using NGPlugin.SeamlessClients;
using SeamlessClient.Messages;
using NGPlugin.Config;
using NGPlugin.BoundarySystem.Sectors;
using System.Windows.Media;
using System.Net.Sockets;
using System;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.BoundarySystem
{

    public class PlayerTransportSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static PlayerDef SendPlayerTo(ulong steamID, SectorAPI targetSector, bool send = true)
        {
            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(steamID));
            if (Identity == null)
            {
                Log.Fatal("Cannot find Identity for " + steamID + "! Skipping Transport!");
                return default;
            }

            PlayerDef def = PlayerDef.GetPlayerWithDestination(Identity.DisplayName, steamID, Identity.IdentityId, targetSector.OnServerID);

            if (send == true)
                SendPlayersTo(new List<PlayerDef> { def });

            return def;
        }

        public static void ReturnToLastSector(List<ulong> SteamIDs)
        {
            foreach (ulong id in SteamIDs)
                ReturnToLastSector(id);
        }

        public static void ReturnToLastSector(ulong SteamID)
        {
            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(SteamID));
            if (Identity == null)
            {
                Log.Fatal($"Cannot find Identity for {SteamID}! Skipping Transport!");
                return;
            }


            PlayerDef SectorUpdate = PlayerDef.GetPlayerDefinition(Identity.DisplayName, SteamID, Identity.IdentityId);
            List<PlayerDef> Players = new List<PlayerDef> { SectorUpdate };
            PlayerSectorMessage ControllerMessage = new PlayerSectorMessage(Players, true);
            ControllerMessage.DirectSendToController(DirectMsgType.GetPlayerData, ReturnToLastSector_RPC);
        }


        private static bool ReturnToLastSector_RPC(Msg message, bool success)
        {
            if (!success || !message.GetMessage(out PlayerSectorMessage msg))
                return false;

            //Set the player target to last serverid
            foreach(var player in msg.AllPlayers)
                player.TargetServerID = player.PreviousServerID;

            SendPlayersTo(msg.AllPlayers, false);
            return true;
        }




        public static PlayerDef SendPlayerTo(ulong steamID, byte targetServer, bool send = true, bool updateDB = true)
        {
            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(steamID));
            if (Identity == null)
            {
                Log.Fatal("Cannot find Identity for " + steamID + "! Skipping Transport!");
                return default;
            }
           
            PlayerDef def = PlayerDef.GetPlayerWithDestination(Identity.DisplayName, steamID, Identity.IdentityId, targetServer);

            if (send == true)
                SendPlayersTo(new List<PlayerDef> { def }, updateDB);

            return def;
        }


        public static void SendPlayersTo(List<ulong> players, byte targetServer, bool updateDB = true)
        {
            List < PlayerDef > defs = new List < PlayerDef >();
            foreach (var player in players)
            {

                PlayerDef def = SendPlayerTo(player, targetServer, false, false);
                if (def.SteamID == 0)
                    continue;

                defs.Add(def);
            }

            SendPlayersTo(defs, updateDB);
        }



        public static void SendPlayersTo(List<PlayerDef> players, bool updateDB = true)
        {
            players.Sort((p1, p2) => p1.TargetServerID.CompareTo(p2.TargetServerID));
            Dictionary<byte,(string ServerIP, ulong LobbyID)> ServerIPs = new Dictionary<byte, (string, ulong)>();




            foreach (PlayerDef player in players)
            {
                if (!RegionHandler.TryGetServer(player.TargetServerID, out ServerAPI targetServer))
                {
                    Log.Info($"{player.PlayerName} couldnt find the target server [{player.TargetServerID}]");
                    continue;
                }
                   

                //If player is already on the target server, skip transport
                if (RegionHandler.ThisServer.ServerID == player.TargetServerID)
                {
                    Log.Info($"Player {player.PlayerName} is already on target server {targetServer.Name}. Skipping transport.");
                    continue;
                }

                OnlineServer onlineServer;
                string ServerIP = string.Empty;
                ulong LobbyID = 0;

                //ResolveIP
                if (!ServerIPs.TryGetValue(player.TargetServerID, out var existingServer))
                {
                    //Check if server is online. Check Whitelist here?
                    OnlineServerSync onlineSync = SyncBase.GetSync<OnlineServerSync>();
                    if (!onlineSync.TryGetOnlineServer(player.TargetServerID, out onlineServer))
                    {
                        Log.Info($"Server {targetServer.Name} is no longer online. Canceling send");
                        continue;
                    }

                    //Server Is Online. ResolveIP
                    if(TryServerIPResolver(targetServer.GameIPAddress, targetServer.GamePort, out ServerIP))
                        ServerIPs.Add(targetServer.ServerID, (ServerIP, onlineServer.LobbyID));
                }
                else
                {
                    //We already have server in dictionary;
                    ServerIP = existingServer.ServerIP;
                    LobbyID = existingServer.LobbyID;
                }


                if (SeamlessControlSync.IsPlayerRunningSeamlessClient(player.SteamID) && (RegionHandler.ThisServer.SectorType == NexusAPI.ConfigAPI.ServerType.SyncedSectored && targetServer.SectorType == NexusAPI.ConfigAPI.ServerType.SyncedSectored))
                {
                    
                    Log.Info($"{player.PlayerName} Is running Seamless! TargetLobby {LobbyID}", Brushes.Coral);
                    //Direct via plugin
                    TransferData seamlessRequest = new TransferData(LobbyID, ServerIP);
                    seamlessRequest.WorldRequest = new WorldRequest(player.SteamID, player.IdentityID, player.PlayerName);
                    Msg.CreateMessage(seamlessRequest, (ushort)MessageType.SeamlessWorldRequest, targetServer.ServerID).Publish();
                }
                else
                {
                    //Direct via mod
                    Log.Info($"Sending player {player.PlayerName}:{player.SteamID} to ID [{player.TargetServerID}] -> {ServerIP} using TorchMod!", Brushes.SpringGreen);
                    ModCommunication.SendMessageTo(new JoinServerMessage(ServerIP), player.SteamID);
                }
            }
               

            if (updateDB)
            {
                PlayerSectorMessage msg = new PlayerSectorMessage(players);
                msg.Publish(MessageType.PlayerTransport, 1);
            }
        }

        public static void SendAllToLobby()
        {
            try
            {
                if (RegionHandler.TryGetServer(RegionHandler.ThisServer.LobbyServerID, out ServerAPI Lobby))
                {
                    if (PlayerTransportSync.TryServerIPResolver(Lobby.GameIPAddress, Lobby.GamePort, out string ServerIP))
                    {
                        ModCommunication.SendMessageToClients(new JoinServerMessage(ServerIP));
                    }

                }
            }
            catch (Exception ex)
            {
                Log.Fatal($"Error sending all players to lobby: {ex.Message}");
            }
            
        }

        private static bool TryServerIPResolver(string address, int port, out string ServerIP)
        {
            if (IPAddress.TryParse(address, out IPAddress dnsAddress))
            {
                //Not using DNS
                ServerIP = address.ToString() + ":" + port;
                return true;
            }
            else
            {

                //If domain name pass directly to player
                ServerIP = address.ToString() + ":" + port;
                return true;


                //using DNS
                ServerIP = string.Empty;

                try
                {
                    // Get the IPHostEntry for the provided address 
                    IPHostEntry hostEntry = Dns.GetHostEntry(address);
                   

                    // Verify the AddressList has at least one entry
                    if (hostEntry.AddressList.Length == 0)
                    {
                        Log.Fatal($"Error: No IP addresses resolved for {address}");
                        return false;
                    }

                    // Return the first resolved IP address along with the port
                    ServerIP = $"{hostEntry.AddressList[0]}:{port}";
                    return true;
                }
                catch (SocketException ex)
                {
                    Log.Fatal($"SocketException: Unable to resolve {address}. {ex.Message}");
                    return false;
                }
                catch (ArgumentNullException)
                {
                    Log.Fatal("Error: The provided address is null.");
                    return false;
                }
                catch (Exception ex)
                {
                    Log.Fatal($"Exception: {ex.Message}");
                    return false;
                }
            }
        }

    }
}
