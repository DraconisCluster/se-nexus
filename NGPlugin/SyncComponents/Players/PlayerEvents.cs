using NexusAPI.Structures;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using System;
using static Sandbox.Game.Multiplayer.MyPlayerCollection;
using VRage.Network;
using System.Text.RegularExpressions;
using VRage.GameServices;
using NexusAPI.Attributes;
using NexusAPI.Messages;
using System.Windows.Media;
using SpaceEngineers.Game.Entities.Blocks;
using Sandbox.Graphics.GUI;
using Sandbox.Game;
using Microsoft.CodeAnalysis;
using NGPlugin.BoundarySystem;
using NGPlugin.Scripts;
using Sandbox.Game.Entities.Cube;
using System.Linq;
using VRage.Game.Components;
using Torch.Managers.PatchManager;
using SeamlessClient.Components;
using System.Reflection;
using NGPlugin.SeamlessClients;
using NexusAPI.Networking;
using NGPlugin.Utilities;
using NGPlugin.LobbySystems;

namespace NGPlugin.SyncComponents.Players
{
    public class PlayerEvents : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly Regex gameIconRegex = new Regex("[\ue030-\ue032]", RegexOptions.IgnoreCase | RegexOptions.Multiline);
        public static event EventHandler<ulong> joinCompleted;
        public static event EventHandler<MyPlayer> playerLeft;
        public static event EventHandler<MyPlayer> playerJoined;

        private MethodInfo AcceptUserSession;

        public PlayerEvents() { }

        public override void Initialize()
        {
            //Fired before a player completely loads in
            MyMultiplayer.Static.ClientJoined += Static_ClientJoined;
            MyMultiplayer.Static.ClientLeft += Static_ClientLeft;
            NetSubscriber.TrySubscribe(MessageType.JoinEvent, PlayerJoinedEvent);
            base.Initialize();
        }


        public override void Patch(PatchManager patcher)
        {
            AcceptUserSession = PatchUtils.GetMethod(typeof(MyDedicatedServerBase), "UserAccepted");
            base.Patch(patcher);
        }

        private static void Static_PlayerJoined(MyIdentity myIdentity, MyPlayer.PlayerId arg2)
        {

            try
            {
                if (arg2.SteamId == Sync.MyId)
                    return;


                joinCompleted?.Invoke(null, arg2.SteamId);

                MyPlayer Player = MySession.Static.Players.GetPlayerById(arg2);

                if (Player == null)
                {
                    Log.Fatal("Player Added but failed to get MyPlayer! Server falling behind?");
                }

                PlayerJoinedMessage msg = new PlayerJoinedMessage();
                msg.Identity = myIdentity.IdentityId;
                msg.DisplayName = myIdentity.DisplayName;
                msg.SteamID = arg2.SteamId;
                msg.JoinDate = DateTime.UtcNow;


                msg.Publish(MessageType.JoinEvent, 0);


                playerJoined?.Invoke(null, Player);

                //Call player event script
                if (ScriptCompiler.TryGetScript(RegionHandler.ThisServer.PlayerEventScript, out CompiledScriptAPI script))
                {
                    script.CompiledObject.OnPlayerJoin(Player.Id.SteamId, myIdentity.DisplayName);
                }


                if (Main.Config.debugMode)
                    Log.Info($"Player {myIdentity.DisplayName} - {arg2.SteamId} - {myIdentity.IdentityId} joined!");


            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }
        }


        private void Static_ClientJoined(ulong arg1, string arg2)
        {
            /* Called before they are loaded in. This is more of a client request join */
            //Identity is null for new players on this method. It is great for getting player data

            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(arg1));
            log.Info($"Player {arg2} - {arg1} joined! IDCheck = {Identity == null}", Brushes.Coral);
            if (Identity == null)
            {


                //Provide welcome message
                return;
            }

            //if(SeamlessControlSync.IsPlayerRunningSeamlessClient(arg1))

            PlayerMetadataSync.loadPlayerData(arg1, Identity);
        }

        private void Static_ClientLeft(ulong steamId, MyChatMemberStateChangeEnum changeStateEnum)
        {
            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(steamId));

            if (Identity == null)
                return;

            var msg = new PlayerLeftMessage();
            msg.Identity = Identity.IdentityId;
            msg.DisplayName = Identity.DisplayName;
            msg.SteamID = steamId;

            msg.Publish(MessageType.PlayerLeftEvent, 1);
        }


        private void PlayerJoinedEvent(Msg message)
        {
            if (!message.GetMessage(out PlayerJoinedMessage msg))
                return;

            if (!MySession.Static.Players.TryGetIdentity(msg.Identity, out MyIdentity PlayerIdentity))
                return;

            
            PlayerIdentity.LastLoginTime = DateTime.Now;
            PlayerIdentity.LastLogoutTime = DateTime.Now;
        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyPlayerCollection), "RemovePlayer", new Type[2] { typeof(MyPlayer), typeof(bool) })]
        private static void OnRemovePlayer(MyPlayer player, bool removeCharacter = true)
        {
            if (player.Id.SteamId == Sync.MyId)
                return;


            playerLeft?.Invoke(null, player);
            PlayerMetadataSync.savePlayerData(player);

  

            //Call player event script
            if (ScriptCompiler.TryGetScript(RegionHandler.ThisServer.PlayerEventScript, out CompiledScriptAPI script))
            {
                script.CompiledObject.OnPlayerLeft(player.Id.SteamId, player.DisplayName);
            }
        }


        /* Dumb chat icon trimming */

        [PatchPrefix]
        [PatchAttribute(typeof(MyDedicatedServerBase), "OnConnectedClient")]
        private static void OnConnectedClient(ref ConnectedClientDataMsg msg, ulong steamId)
        {
            msg.Name = PlatformIcon.TrimIcon(msg.Name);
        }

        [PatchPrefix]
        [PatchAttribute(typeof(MyPlayerCollection), "OnNewPlayerRequest")]
        private static void OnNewPlayerRequestPrefix(ref NewPlayerRequestParameters parameters)
        {
            parameters.DisplayName = PlatformIcon.TrimIcon(parameters.DisplayName);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyPlayerCollection), "OnNewPlayerRequest")]
        private static void OnNewPlayerRequestPostfix(ref NewPlayerRequestParameters parameters)
        {
            MyPlayer.PlayerId ID = new MyPlayer.PlayerId(parameters.ClientSteamId, parameters.PlayerSerialId);
            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(ID);
            Static_PlayerJoined(Identity, ID);
        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyReplicationServer), "SendJoinResult")]
        public static bool SendJoinResult(ref JoinResultMsg msg, ulong sendTo)
        {
            if (SeamlessControlSync.IsPlayerRunningSeamlessClient(sendTo) && msg.JoinResult == JoinResult.AlreadyJoined)
                return false;

            //if(Main.Config.debugMode)

            return true;
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MyButtonPanel), "ActivateButton")]
        public static void ActivateButton(MyButtonPanel __instance, int index)
        {
            ulong SteamID = MyEventContext.Current.Sender.Value;
            long playerId = MySession.Static.Players.TryGetIdentityId(SteamID);

            string subType = __instance.BlockDefinition.Id.SubtypeId.ToString();

            if (string.IsNullOrEmpty(__instance.CustomData))
                return;

            try
            {

                //If its for a single spawn pad
                if (string.Equals(subType, "SpawnPadSingle"))
                {
                    SpawnPadSync.SpawnPadClicked(__instance, SteamID, playerId);
                    return;
                }


                var isNPC = MySession.Static.Players.IdentityIsNpc(__instance.BuiltBy);

                if(Main.Config.debugMode)
                    Log.Info($"Button Pressed! IsNPC? {isNPC}");

                if (isNPC)
                {
                    WebsiteURL(__instance.CustomData, SteamID, playerId);
                    ButtonScript(__instance, SteamID, playerId);
                }

            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        private static bool WebsiteURL(string customData, ulong SteamID, long playerID)
        {
            if (!customData.StartsWith("Website:"))
                return false;

            string Website = "Website:";
            string LeftOver = customData.Substring(Website.Length);

            if (string.IsNullOrEmpty(LeftOver))
                return false;

            if (MyGuiSandbox.IsUrlWhitelisted(LeftOver))
            {
                MyVisualScriptLogicProvider.OpenSteamOverlay(LeftOver, playerID);
            }
            else
            {
                MyVisualScriptLogicProvider.OpenSteamOverlay($"https://steamcommunity.com/linkfilter/?url={LeftOver}", playerID);
            }

            return true;

        }

        private static bool ButtonScript(MyButtonPanel __instance, ulong Steam, long PlayerID)
        {
            string ID = "ScriptName:";
            if (!__instance.CustomData.StartsWith(ID))
                return false;

            string ScriptName = __instance.CustomData.Substring(ID.Length);

            if(Main.Config.debugMode)
                Log.Info($"Attempting to load button script {ScriptName}");

            if (ScriptCompiler.TryGetScript(ScriptName, out CompiledScriptAPI script))
            {
                script.CompiledObject.NexusButtonAction(__instance, Steam, PlayerID);
            }

            return true;
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MyRespawnComponent), "CanPlayerSpawn", new Type[] { typeof(long), typeof(bool) })]
        private static void CanPlayerSpawn(ref bool __result, MyRespawnComponent __instance, long playerId, bool acceptPublicRespawn)
        {
            //This is for respawn sharing
            if (!Main.Config.EnableRespawnShare)
                return;

            MyTerminalBlock entity = __instance.Entity;
            if (!entity.IsWorking || entity.OwnerId == 0 || !entity.IsFunctional)
                return;

            try
            {
                string[] Users = entity.CustomData.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);

                //Check if the medbay has public keyword in custom data
                if (Users.Any(s => s.Equals("public", StringComparison.OrdinalIgnoreCase)))
                {
                    __result = true;
                    return;
                }


                //Get player SteamID
                ulong SteamID = MySession.Static.Players.TryGetSteamId(playerId);
                if (SteamID != 0)
                {
                    if (Users.Any(s => s.Equals(SteamID.ToString())))
                    {
                        __result = true;
                        return;
                    }
                }

                //GetPlayerFaction
                MyFaction Fac = MySession.Static.Factions.GetPlayerFaction(playerId);
                if (Fac != null)
                {
                    if (Users.Any(s => s.Equals(Fac.Tag.ToString())))
                    {
                        __result = true;
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        /*
         *  20:01:20.1014 [WARN]   SyncBase: Initialize
20:01:20.1014 [WARN]   SyncBase: SaveSync_ServerSaved
20:01:20.1014 [WARN]   SyncBase: savePlayerData
20:01:20.1014 [WARN]   SyncBase: loadPlayerData
20:01:20.1014 [WARN]   SyncBase: OnMessageProcessed
20:01:20.1014 [WARN]   SyncBase: ApplyPlayerData
20:01:20.1014 [WARN]   SyncBase: GetAllGPSPoints
20:01:20.1014 [WARN]   SyncBase: get_ShouldRun
20:01:20.1014 [WARN]   SyncBase: set_ShouldRun
20:01:20.1014 [WARN]   SyncBase: get_ShouldPatch
20:01:20.1014 [WARN]   SyncBase: set_ShouldPatch
20:01:20.1014 [WARN]   SyncBase: Started
20:01:20.1014 [WARN]   SyncBase: Stop
20:01:20.1014 [WARN]   SyncBase: Update60
20:01:20.1014 [WARN]   SyncBase: Patch
20:01:20.1014 [WARN]   SyncBase: Equals
20:01:20.1014 [WARN]   SyncBase: GetHashCode
20:01:20.1014 [WARN]   SyncBase: Finalize
20:01:20.1014 [WARN]   SyncBase: GetType
20:01:20.1014 [WARN]   SyncBase: MemberwiseClone
20:01:20.1014 [WARN]   SyncBase: ToString
         * 
         * 
         */

    }
}
