using NGController.Services;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NLog;
using System;

namespace NGController.SyncComponents
{
    public class ChatSync : ControllerServiceAPI
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private DiscordService _Dservice;
        private ControllerConfigService _ControllerConfigService;

        /// <summary>
        /// Raised for each game chat message to show in the controller: from the servers (on a network thread), and
        /// those sent from the controller itself (on the caller's thread).
        /// </summary>
        public event Action<ChatSyncMessage> MessageReceived;

        public ChatSync(DiscordService dService, ControllerConfigService configService)
        {
            _Dservice = dService;
            _ControllerConfigService = configService;
        }

        public override void StartNetworking()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ChatSync, ReceivedMessage);
            base.StartNetworking();
        }

        /// <summary>
        /// Sends a message from the controller to global chat on every server.
        /// </summary>
        public void SendGlobal(string text)
        {
            ChatSyncMessage msg = new ChatSyncMessage();
            msg.AuthorDisplayName = "[Controller]";
            msg.Text = text;
            msg.Channel = 0; // Global
            msg.Color = 4282578293;

            msg.Publish(NexusAPI.Structures.MessageType.ChatSync); // 0 = all servers

            // The controller does not receive its own messages, so show it here.
            MessageReceived?.Invoke(msg);
        }

        private async void ReceivedMessage(Msg Received)
        {
            if (!Received.GetMessage(out ChatSyncMessage msg))
                return;

            //Only show logging for valid channels. (We use extra channels for custom discord stuff)
            if (msg.Channel < 4)
            {
                Log.Info($"[Channel: {msg.Channel}] [{msg.Author}]: {msg.Text}");
                MessageReceived?.Invoke(msg);
            }

            await _Dservice.msgSystem.ProcessIncomingServerChat(Received.fromServer, msg);
        }
    }
}
