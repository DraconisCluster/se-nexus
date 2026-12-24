using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Gui;
using VRage.GameServices;

namespace Torch.API.Managers
{
    public readonly struct TorchChatMessage
    {
        public readonly ulong? AuthorSteamId;
        public readonly string Message;
        public readonly ChatChannel Channel;
        public readonly long Target;
        public readonly ChatMessageCustomData? CustomData;

        public TorchChatMessage(ulong authorSteamId, string message, ChatChannel channel, long target, ChatMessageCustomData? customData)
        {
            AuthorSteamId = authorSteamId;
            Message = message;
            Channel = channel;
            Target = target;
            CustomData = customData;
        }
    }

    public delegate void MessageRecievedDel(TorchChatMessage msg, ref bool consumed);
}

namespace Torch.Managers.ChatManager
{
    using Torch.API.Managers;

    /// <summary>
    /// Raises <see cref="MessageRecieved"/> from the same game event as Torch. The game raises it after a message was
    /// relayed, so chat commands, which Magnetar takes out before that, are never seen here.
    /// </summary>
    public sealed class ChatManagerServer
    {
        private MyMultiplayerBase multiplayer;

        public event MessageRecievedDel MessageRecieved;

        internal void Attach(MyMultiplayerBase source)
        {
            Detach();
            multiplayer = source;
            if (multiplayer != null)
                multiplayer.ChatMessageReceived += OnChatMessage;
        }

        internal void Detach()
        {
            if (multiplayer != null)
                multiplayer.ChatMessageReceived -= OnChatMessage;
            multiplayer = null;
        }

        private void OnChatMessage(ulong author, string text, ChatChannel channel, long target, ChatMessageCustomData? customData)
        {
            bool consumed = false;
            MessageRecieved?.Invoke(new TorchChatMessage(author, text, channel, target, customData), ref consumed);
        }
    }
}
