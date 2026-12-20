using HarmonyLib;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Gui;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.World;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.SyncComponents.Players
{
    public class PlayerMetadataSync : SyncBase
    {
        //We should only need to publish this data
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static MethodInfo AdminSettingsChangedClient;

        public PlayerMetadataSync() { }

        public override bool ShouldRun()
        {
            return RegionHandler.ThisServer.SectorType == NexusAPI.ConfigAPI.ServerType.SyncedSectored;
        }

        public override void Patch(PatchManager patcher)
        {
            AdminSettingsChangedClient = AccessTools.Method(typeof(MyGuiScreenAdminMenu), "AdminSettingsChangedClient");
            if (AdminSettingsChangedClient == null)
            {
                Log.Warn("Failed to find AdminSettingsChangedClient method via reflection");
            }
            base.Patch(patcher);
        }



        public override void Initialize()
        {
            SaveSync.ServerSaved += SaveSync_ServerSaved;
            base.Initialize();
        }

        private void SaveSync_ServerSaved(object sender, EventArgs e)
        {
            //On server saved, loop through all players and save their player data
            foreach (var player in MySession.Static.Players.GetOnlinePlayers())
            {
                if (player.IsBot)
                    continue;

                savePlayerData(player);
            }
        }

        public static void savePlayerData(MyPlayer player)
        {
            PlayerMetadataMessage msg = new PlayerMetadataMessage();
            msg.IdentityId = player.Identity.IdentityId;
            msg.SteamID = player.Id.SteamId;
            msg.OnCluster = RegionHandler.ThisCluster?.ClusterID ?? 0;

            msg.SavedGPSCollection = NetUtils.Serialize(GetAllGPSPoints(msg.IdentityId));
            msg.BuildColorSlots = NetUtils.Serialize(player.BuildColorSlots);
            msg.SelectedBuildColor = NetUtils.Serialize(player.SelectedBuildColor);
            msg.SelectedBuildColorSlot = player.SelectedBuildColorSlot;


            if (MySession.Static.RemoteAdminSettings.TryGetValue(msg.SteamID, out AdminSettingsEnum adminEnumValue))
                msg.PlayerAdminSettings = (int)adminEnumValue;
            else
                msg.PlayerAdminSettings = 0;

            msg.CreativeToolsEnabled = MySession.Static.CreativeToolsEnabled(msg.SteamID);

            MyToolbar ToolBar = MySession.Static.Toolbars.TryGetPlayerToolbar(player.Id);
            if (ToolBar != null)
            {
                //SerializeToolbar
                msg.ToolBar = EntitySerializer.SerializeOB(ToolBar.GetObjectBuilder());
            }


            msg.BuildArmorSkin = player.BuildArmorSkin;

            if (Main.Config.debugMode)
                Log.Info($"Sending player data for {player.DisplayName}");

            msg.Publish(NexusAPI.Structures.MessageType.SavePlayerMetaData, 1);

        }



        public static void loadPlayerData(ulong steamID, MyIdentity identity)
        {
            PlayerMetadataMessage msg = new PlayerMetadataMessage();
            msg.SteamID = steamID;
            msg.IdentityId = identity.IdentityId;
            msg.OnCluster = RegionHandler.ThisCluster?.ClusterID ?? 0;

            msg.DirectSendToController(NexusAPI.Structures.DirectMsgType.RequestPlayerMetaData, OnMessageProcessed);

        }

        private static bool OnMessageProcessed(Msg message, bool success)
        {
            if (!success)
            {
                Log.Fatal("Failed to get player data!");
                return false;
            }

            if (!message.GetMessage(out PlayerMetadataMessage playerData))
                return false;

            if (Main.Config.debugMode)
                Log.Info($"Received {playerData.SteamID} meta data");


            /* Process data and apply */






            long IdentityID = MySession.Static.Players.TryGetIdentityId(playerData.SteamID);


            AsyncInvoke.InvokeAsync(() => ApplyPlayerData(IdentityID, playerData.SteamID, playerData));
            return true;
        }


        private static void ApplyPlayerData(long identityID, ulong PlayerID, PlayerMetadataMessage playerData)
        {
            try
            {
                var NewGPSCollection = NetUtils.Deserialize<List<MyObjectBuilder_Gps.Entry>>(playerData.SavedGPSCollection);
                var BuildColorSlots = NetUtils.Deserialize<List<Vector3>>(playerData.BuildColorSlots);
                var PlayerToolBar = EntitySerializer.DeserializeOB<MyObjectBuilder_Toolbar>(playerData.ToolBar);

                if (NewGPSCollection != null)
                {
                    //Apply GPS Crap
                    List<IMyGps> PlayerGPSCollection = new List<IMyGps>();
                    MySession.Static.Gpss.GetGpsList(identityID, PlayerGPSCollection);

                    //Delete any existing
                    foreach (IMyGps gps in PlayerGPSCollection)
                    {

                        //Skip any gps points that are being discarded
                        if (gps.DiscardAt != null)
                            continue;


                        MySession.Static.Gpss.SendDeleteGpsRequest(identityID, gps.Hash);
                    }


                    if (Main.Config.debugMode)
                    {
                        Log.Info($"Total GPS Points {PlayerID} Received: " + NewGPSCollection.Count);
                    }


                    foreach (MyObjectBuilder_Gps.Entry gps in NewGPSCollection)
                    {
                        MyGps NewGPS = new MyGps(gps);


                        //if (NewGPS.Name.Contains("Body Location - ") || NewGPS.Name.Contains("unknown signal", StringComparison.OrdinalIgnoreCase))

                        MySession.Static.Gpss.SendAddGpsRequest(identityID, ref NewGPS, 0, false);

                    }
                }

                MyPlayer.PlayerId Id = new MyPlayer.PlayerId(PlayerID, 0);
                if (MyCubeBuilder.AllPlayersColors != null && BuildColorSlots != null)
                {
                    MyCubeBuilder.AllPlayersColors.Remove(Id);
                    MyCubeBuilder.AllPlayersColors.Add(Id, BuildColorSlots);
                }

                bool SetHotBar = false;
                if (PlayerToolBar != null)
                {
                    MySession.Static.Toolbars.RemovePlayerToolbar(Id);
                    MyToolbar HotBar = new MyToolbar(MyToolbarType.Character);
                    HotBar.Init(PlayerToolBar, null, true);
                    MySession.Static.Toolbars.AddPlayerToolbar(Id, HotBar);
                    SetHotBar = true;
                }



                if(playerData.PlayerAdminSettings != 0)
                {
                    //If we are not zero, then we have admin settings that need to be applied
                    if (MySession.Static.RemoteAdminSettings.ContainsKey(PlayerID))
                    {
                        MySession.Static.RemoteAdminSettings[PlayerID] = (AdminSettingsEnum)playerData.PlayerAdminSettings;
                    }
                    else
                    {
                        MySession.Static.RemoteAdminSettings.Add(PlayerID, (AdminSettingsEnum)playerData.PlayerAdminSettings);
                        GameEvents.RaiseStaticEvent<AdminSettingsEnum, ulong>(AdminSettingsChangedClient, (AdminSettingsEnum)playerData.PlayerAdminSettings, PlayerID);
                    }


                }
                else
                {
                    //Remove if 0
                    MySession.Static.RemoteAdminSettings.Remove(PlayerID);
                }


               


                MySession.Static.EnableCreativeTools(PlayerID, playerData.CreativeToolsEnabled);
              

                Log.Info($"Updated {PlayerID} PlayerData. [GPS: {NewGPSCollection?.Count ?? 0}, HotBar {SetHotBar}]", Brushes.SpringGreen);
            }
            catch (Exception e)
            {
                Log.Fatal(e);
            }
        }




        private static List<MyObjectBuilder_Gps.Entry> GetAllGPSPoints(long identityID)
        {
            List<IMyGps> GpsList = new List<IMyGps>();
            MySession.Static.Gpss.GetGpsList(identityID, GpsList);

            List<MyObjectBuilder_Gps.Entry> PlayerGPSCollection = new List<MyObjectBuilder_Gps.Entry>();
            foreach (MyGps GPS in GpsList)
            {


                if (GPS.DiscardAt.HasValue || GPS.IsContainerGPS)
                    continue;

                PlayerGPSCollection.Add(MySession.Static.Gpss.GetObjectBuilderEntry(GPS as MyGps));
            }

            return PlayerGPSCollection;
        }




    }
}
