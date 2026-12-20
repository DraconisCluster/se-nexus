using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Gui;
using Sandbox.Game.World;
using System.Collections.Generic;
using System.Reflection;
using NGPlugin.Config;
using Torch.API.Managers;
using Torch.Managers.ChatManager;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Network;

namespace NGPlugin.SyncComponents.Chat
{
    public class ChatSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private static MethodInfo OnChatMessageReceived_SingleTarget;
        private static MethodInfo OnChatMessageReceived_BroadcastExcept;

        private static ChatManagerServer _ChatManager;

        private readonly Configs config;

        public ChatSync(Configs config)
        {
            this.config = config;
        }

        public override bool ShouldRun()
        {
            return config.EnableChatSync;
        }

        public override void Started()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ChatSync, ReceivedMessage);
            base.Started();
        }

        public override void Patch(PatchManager patcher)
        {
            OnChatMessageReceived_SingleTarget = AccessTools.Method(typeof(MyMultiplayerBase), "OnChatMessageReceived_SingleTarget");
            OnChatMessageReceived_BroadcastExcept = AccessTools.Method(typeof(MyMultiplayerBase), "OnChatMessageReceived_BroadcastExcept");

          


            base.Patch(patcher);
        }

        public override void Loaded()
        {
            _ChatManager = Main.ServerSession.Managers.GetManager<ChatManagerServer>();
            _ChatManager.MessageRecieved += _ChatManager_MessageReceived;

            base.Loaded();
        }

        private void _ChatManager_MessageReceived(TorchChatMessage message, ref bool consumed)
        {
            if ((message.AuthorSteamId == 0) || consumed || (ChatChannel)message.Channel == ChatChannel.BroadcastController)
                return;

            if(message.AuthorSteamId == null)
                return;


            ulong steamID = message.AuthorSteamId.Value;
            long identityID = 0;

            if (MySession.Static.Players.TryGetPlayerBySteamId(steamID, out MyPlayer p))
                identityID = p.Identity.IdentityId;


            /* Construct chat msg */
            ChatSyncMessage netMsg = new ChatSyncMessage();
            netMsg.Text = message.Message;
            netMsg.Author = steamID;
            netMsg.Channel = (byte)message.Channel;
            netMsg.TargetId = message.Target;
            netMsg.CustomAuthorName = GetMemberName(steamID);
            netMsg.senderID = steamID;
            netMsg.senderIdentity = identityID;
            netMsg.AuthorDisplayName = MyMultiplayer.Static?.GetMemberName(steamID) ?? "Player";

            ulong value = MyEventContext.Current.Sender.Value;

            if(config.debugMode)
                log.Info($"Chat Message from {netMsg.AuthorDisplayName} (EventID: {value}, IdentityID: {netMsg.senderIdentity}) in Channel {(ChatChannel)netMsg.Channel} with Target {netMsg.TargetId}: {netMsg.Text}");


            switch ((ChatChannel)message.Channel)
            {
                case ChatChannel.Faction:

                    // If the target ID is 0, it means the message is not directed to a specific faction
                    if (message.Target == 0)
                        return;

                    // Attempt to get the faction by ID
                    IMyFaction myFaction = MySession.Static.Factions.TryGetFactionById(message.Target);
                    if (myFaction == null)
                        return;

                    // Get the display tag of the faction
                    netMsg.FactionDisplayName = myFaction.Tag;
                    break;



                case ChatChannel.BroadcastController:
                    netMsg.AuthorDisplayName = message.CustomData.Value.AuthorName;
                    break;





                default:
                    break;
            }



            //User chat abbreviations
            if (config.EnableServerAbbreviations)
            {
                netMsg.AuthorDisplayName = $"[{RegionHandler.ThisServer.ServerAbbreviation}] {netMsg.AuthorDisplayName}";
            }
            else
            {
                netMsg.AuthorDisplayName = $"[{config.ServerID}] {netMsg.AuthorDisplayName}";
            }

            netMsg.Publish(NexusAPI.Structures.MessageType.ChatSync);


            return; // Prevent original method execution
        }

        private void ReceivedMessage(Msg Received)
        {
            if (Received.fromServer == ServerID || MyMultiplayer.Static == null)
                return;

            if (!Received.GetMessage(out ChatSyncMessage msg))
                return;

            switch ((ChatChannel)msg.Channel)
            {

                case ChatChannel.Global:
                    SendGlobal(msg.senderID, msg);
                    break;

                case ChatChannel.Faction:
                    SendFaction(msg.senderID, msg);
                    break;

                case ChatChannel.Private:
                    SendPrivate(msg.senderID, msg);
                    break;

                //What is this?
                case ChatChannel.ChatBot:
                    break;

                case ChatChannel.BroadcastController:
                    SendBroadcastController(msg.senderID, msg);
                    break;

                case ChatChannel.GlobalScripted:
                    SendGlobalScripted(msg.senderID, msg);
                    break;

                default:

                    break;
            }
        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyMultiplayerBase), "OnChatMessageReceived_SingleTarget")]
        private static bool OnChatMessageReceived_SingleTarget_Prefix(ChatMsg msg)
        {
            return false;
        }

        private static ScriptedChatMsg getScriptedMsg(ChatSyncMessage msg)
        {
            ScriptedChatMsg scripted = new ScriptedChatMsg();
            scripted.Author = msg.AuthorDisplayName ?? msg.CustomAuthorName ?? "Server";
            scripted.Target = msg.TargetId;
            scripted.Text = msg.Text;
            scripted.Font = "White";
            scripted.Color = VRageMath.Color.Orange;

            if (msg.Color != 0)
                scripted.Color = new VRageMath.Color(msg.Color);

            return scripted;
        }

        private static ChatMsg getChatMsg(ChatSyncMessage msg)
        {
            ChatMsg chatMsg = default(ChatMsg);

            chatMsg.Text = msg.Text;
            chatMsg.Author = msg.Author;
            chatMsg.Channel = (byte)(Sandbox.Game.Gui.ChatChannel)msg.Channel;
            chatMsg.TargetId = msg.TargetId;
            if (!string.IsNullOrEmpty(msg.AuthorDisplayName))
                chatMsg.CustomData = new VRage.GameServices.ChatMessageCustomData(msg.AuthorDisplayName);
            return chatMsg;
        }






        private static void SendGlobal(ulong sender, ChatSyncMessage cMsg)
        {
            ScriptedChatMsg A = getScriptedMsg(cMsg);
            if (MySession.Static.IsUserAdmin(sender))
            {
                A.Color = VRageMath.Color.Purple;
            }

            MyMultiplayerBase.SendScriptedChatMessage(ref A);
        }

        private static void SendFaction(ulong sender, ChatSyncMessage cMsg)
        {
            ChatMsg chatMsgFaction = getChatMsg(cMsg);

            long ID = MySession.Static.Players.TryGetIdentityId(cMsg.Author);

            IMyFaction myFaction = MySession.Static.Factions.TryGetFactionById(chatMsgFaction.TargetId);
            if (myFaction == null)
                return;


            foreach (KeyValuePair<long, MyFactionMember> member in myFaction.Members)
            {
                if (!MySession.Static.Players.IsPlayerOnline(member.Value.PlayerId))
                    continue;


                ulong num4 = MySession.Static.Players.TryGetSteamId(member.Value.PlayerId);
                if (num4 != 0L && num4 != chatMsgFaction.Author)
                    GameEvents.RaiseStaticEvent<ChatMsg>(OnChatMessageReceived_SingleTarget, chatMsgFaction, new EndpointId(num4));
            }
        }

        private static void SendPrivate(ulong sender, ChatSyncMessage cMsg)
        {

            ChatMsg chatMsgPrivate = getChatMsg(cMsg);
            ulong num3 = MySession.Static.Players.TryGetSteamId(chatMsgPrivate.TargetId);
            if (num3 != 0L && num3 != chatMsgPrivate.Author)
                GameEvents.RaiseStaticEvent<ChatMsg>(OnChatMessageReceived_SingleTarget, chatMsgPrivate, new EndpointId(num3));
        }

        private static void SendGlobalScripted(ulong sender, ChatSyncMessage cMsg)
        {
            ChatMsg chatMsgGlobalScripted = getChatMsg(cMsg);


            if (chatMsgGlobalScripted.TargetId <= 0)
            {
                GameEvents.RaiseStaticEvent<ChatMsg>(OnChatMessageReceived_BroadcastExcept, chatMsgGlobalScripted);
                return;
            }

            ulong num2 = MySession.Static.Players.TryGetSteamId(chatMsgGlobalScripted.TargetId);
            if (num2 != 0L)
                GameEvents.RaiseStaticEvent<ChatMsg>(OnChatMessageReceived_SingleTarget, chatMsgGlobalScripted, new EndpointId(num2));


        }

        private static void SendBroadcastController(ulong sender, ChatSyncMessage cMsg)
        {
            ChatMsg chatMsgGlobalScripted = getChatMsg(cMsg);
            //Implement Broadcast
        }

        public static string GetMemberName(ulong steamId)
        {
            if (MyMultiplayer.Static == null)
                return "Player";
            return MyMultiplayer.Static.GetMemberName(steamId) ?? $"Player_{steamId}";
        }

        private static bool isMessageSpam(long identity, string test)
        {
            return false;
        }



    }
}
