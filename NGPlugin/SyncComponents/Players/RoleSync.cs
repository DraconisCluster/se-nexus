using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Gui;
using Sandbox.Game.World;
using System.Reflection;
using Torch.Managers.PatchManager;
using VRage.Game.ModAPI;
using VRage.Network;
using static NGPlugin.SyncComponents.Players.PlayerRoleMessage;

namespace NGPlugin.SyncComponents.Players
{
    public class RoleSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static bool AllowRequest = true;

        private static MethodInfo PromoteLevelSet;
        private static MethodInfo AdminSettingsChangedClient;

        public override void Started()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.RoleSync, ReceivedMessage);
            base.Started();
        }

        public override bool ShouldRun()
        {
            return RegionHandler.isSynced;
        }

        public override void Patch(PatchManager patcher)
        {
            PromoteLevelSet = AccessTools.Method(typeof(MySession), "OnPromoteLevelSet");
            AdminSettingsChangedClient = AccessTools.Method(typeof(MyGuiScreenAdminMenu), "AdminSettingsChangedClient");
            base.Patch(patcher);
        }

        private async void ReceivedMessage(Msg Received)
        {
            if (!Received.GetMessage<PlayerRoleMessage>(out PlayerRoleMessage msg))
                return;

            if (Main.Config.debugMode)
                log.Error($"Received RoleSync update! {msg.MessageType}");

            await AsyncInvoke.InvokeAsync(() =>
            {
                AllowRequest = false;

                switch (msg.MessageType)
                {
                    case RolySyncMessage.PromoteLevelChanged:
                        MySession.Static.SetUserPromoteLevel(msg.SteamID, msg.PromoteLevel);
                        GameEvents.RaiseStaticEvent<ulong, MyPromoteLevel>(PromoteLevelSet, msg.SteamID, msg.PromoteLevel);
                        break;


                    case RolySyncMessage.ClientBanned:
                        MyMultiplayer.Static.BanClient(msg.SteamID, msg.Banned);
                        break;


                    case RolySyncMessage.ClientKicked:
                        MyMultiplayer.Static.KickClient(msg.SteamID, msg.kicked, msg.Add);
                        break;


                        //need to implement chat muting
                    case RolySyncMessage.PlayerMuted:
                        break;


                    case RolySyncMessage.AdminSettingsChanged:
                        MySession.Static.RemoteAdminSettings[msg.SteamID] = msg.NewAdminSettings;
                        GameEvents.RaiseStaticEvent<AdminSettingsEnum, ulong>(AdminSettingsChangedClient, msg.NewAdminSettings, msg.SteamID);
                        break;
                }

                AllowRequest = true;

            });
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MySession), "OnPromoteLevelSet")]
        private static void OnPromoteLvlSet(ulong steamId, MyPromoteLevel level)
        {
            if (!AllowRequest)
                return;


            ulong id = MyEventContext.Current.Sender.Value;
            if (!MySession.Static.IsUserAdmin(id) || !MySession.Static.IsUserModerator(id))
            {
                (MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(id);
                return;
            }

            PlayerRoleMessage.SetPromoteLevel(steamId, level);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyDedicatedServerBase), "BanClient")]
        private static void BanClient(ulong userId, bool banned)
        {
            if (!AllowRequest)
                return;

            ulong id = MyEventContext.Current.Sender.Value;
            if (!MySession.Static.IsUserAdmin(id) || !MySession.Static.IsUserModerator(id))
            {
                (MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(id);
                return;
            }


            PlayerRoleMessage.BanClient(userId, banned);

        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyMultiplayerServerBase), "KickClient")]
        private static void clientKicked(ulong userId, bool kicked = true, bool add = true)
        {
            if (!AllowRequest)
                return;


            ulong id = MyEventContext.Current.Sender.Value;
            if (!MySession.Static.IsUserAdmin(id) || !MySession.Static.IsUserModerator(id))
            {
                (MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(id);
                return;
            }

            PlayerRoleMessage.KickClient(userId, kicked, add);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyGuiScreenAdminMenu), "AdminSettingsChanged")]
        private static void AdminSettingsChanged(AdminSettingsEnum settings)
        {
            if (!AllowRequest)
                return;

            ulong value = MyEventContext.Current.Sender.Value;
            if (MySession.Static.OnlineMode != 0 && (((settings & AdminSettingsEnum.AdminOnly) > AdminSettingsEnum.None && !MySession.Static.IsUserAdmin(value)) || !MySession.Static.IsUserModerator(value)))
            {
                (MyMultiplayer.Static as MyMultiplayerServerBase).ValidationFailed(MyEventContext.Current.Sender.Value);
                return;
            }

            PlayerRoleMessage.AdminSettingsChanged(value, settings);
        }

    }




    [ProtoContract]
    public class PlayerRoleMessage : MessageBase
    {
        public enum RolySyncMessage
        {
            PromoteLevelChanged,
            ClientBanned,
            ClientKicked,
            PlayerMuted,
            AdminSettingsChanged
        }


        [ProtoMember(1)]
        public ulong SteamID;

        [ProtoMember(2)]
        public RolySyncMessage MessageType;

        [ProtoMember(3)]
        public bool Banned;

        [ProtoMember(4)]
        public bool Muted;

        [ProtoMember(5)]
        public MyPromoteLevel PromoteLevel;

        [ProtoMember(6)]
        public AdminSettingsEnum NewAdminSettings;


        [ProtoMember(8)]
        public bool kicked;

        [ProtoMember(9)]
        public bool Add;




        public PlayerRoleMessage() { }

        public static void SetPromoteLevel(ulong Steamid, MyPromoteLevel PromoteLevel = MyPromoteLevel.None)
        {
            PlayerRoleMessage msg = new PlayerRoleMessage();
            msg.MessageType = RolySyncMessage.PromoteLevelChanged;
            msg.SteamID = Steamid;
            msg.PromoteLevel = PromoteLevel;
            msg.Publish(NexusAPI.Structures.MessageType.RoleSync);
        }


        public static void BanClient(ulong SteamID, bool Banned)
        {
            PlayerRoleMessage msg = new PlayerRoleMessage();
            msg.MessageType = RolySyncMessage.ClientBanned;
            msg.SteamID = SteamID;
            msg.Banned = Banned;
            msg.Publish(NexusAPI.Structures.MessageType.RoleSync);
        }

        public static void KickClient(ulong SteamID, bool Kicked, bool Add)
        {
            PlayerRoleMessage msg = new PlayerRoleMessage();
            msg.MessageType = RolySyncMessage.ClientKicked;
            msg.SteamID = SteamID;
            msg.kicked = Kicked;
            msg.Add = Add;
            msg.Publish(NexusAPI.Structures.MessageType.RoleSync);
        }

        public static void PlayerMute(ulong SteamID, bool Muted)
        {
            PlayerRoleMessage msg = new PlayerRoleMessage();
            msg.MessageType = RolySyncMessage.PlayerMuted;
            msg.Muted = Muted;
            msg.SteamID = SteamID;
            msg.Publish(NexusAPI.Structures.MessageType.RoleSync);
        }

        public static void AdminSettingsChanged(ulong SteamID, AdminSettingsEnum NewAdminSettings)
        {
            PlayerRoleMessage msg = new PlayerRoleMessage();
            msg.MessageType = RolySyncMessage.AdminSettingsChanged;
            msg.NewAdminSettings = NewAdminSettings;
            msg.SteamID = SteamID;
            msg.Publish(NexusAPI.Structures.MessageType.RoleSync);
        }






    }
}
