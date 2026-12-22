// Server side of the Torch mod (steam workshop 3270275515): the messages that make a client switch server.
// The wire format comes from Torch.Mod in https://github.com/TorchAPI/Torch (Apache-2.0) and must not change: clients
// run the workshop mod's copy of these classes. Public because controller scripts use them too.
using System;
using System.Collections.Generic;
using System.Linq;
using NGPlugin.Utilities;
using ProtoBuf;
using Sandbox.ModAPI;
using Torch.Mod.Messages;
using VRage.Game.ModAPI;

namespace Torch.Mod
{
    public static class ModCommunication
    {
        public const ushort NET_ID = 4352;
        public const ulong WorkshopId = 3270275515;

        public static void SendMessageTo(MessageBase message, ulong target) => Send(message, () => new[] { target });

        public static void SendMessageToClients(MessageBase message) => Send(message, OnlinePlayers);

        public static void SendMessageExcept(MessageBase message, params ulong[] ignoredUsers) =>
            Send(message, () => OnlinePlayers().Except(ignoredUsers));

        private static void Send(MessageBase message, Func<IEnumerable<ulong>> targets)
        {
            byte[] data = MyAPIGateway.Utilities.SerializeToBinary(message);

            GameThread.Run(() =>
            {
                foreach (ulong target in targets())
                    MyAPIGateway.Multiplayer.SendMessageTo(NET_ID, data, target);
            });
        }

        private static IEnumerable<ulong> OnlinePlayers()
        {
            var players = new List<IMyPlayer>();
            MyAPIGateway.Players.GetPlayers(players);
            return players.Select(x => x.SteamUserId).Where(x => x != MyAPIGateway.Multiplayer.MyId).ToList();
        }
    }
}

namespace Torch.Mod.Messages
{
    // Includes 3 (VoxelResetMessage) and 5 (DrawDebug) are never sent by Nexus
    [ProtoContract]
    [ProtoInclude(1, typeof(DialogMessage))]
    [ProtoInclude(2, typeof(NotificationMessage))]
    [ProtoInclude(4, typeof(JoinServerMessage))]
    public abstract class MessageBase
    {
        [ProtoMember(101)]
        public ulong SenderId;
    }

    [ProtoContract]
    public class DialogMessage : MessageBase
    {
        [ProtoMember(201)]
        public string Title;
        [ProtoMember(202)]
        public string Subtitle;
        [ProtoMember(203)]
        public string Prefix;
        [ProtoMember(204)]
        public string Content;
        [ProtoMember(205)]
        public string ButtonText;

        public DialogMessage() { }

        public DialogMessage(string title, string subtitle, string content)
            : this(title, null, subtitle, content) { }

        public DialogMessage(string title = null, string prefix = null, string subtitle = null, string content = null, string buttonText = null)
        {
            Title = title;
            Subtitle = subtitle;
            Prefix = prefix ?? string.Empty;
            Content = content;
            ButtonText = buttonText;
        }
    }

    [ProtoContract]
    public class NotificationMessage : MessageBase
    {
        [ProtoMember(201)]
        public string Message;
        [ProtoMember(202)]
        public string Font;
        [ProtoMember(203)]
        public int DisappearTimeMs;

        public NotificationMessage() { }

        public NotificationMessage(string message, int disappearTimeMs, string font)
        {
            Message = message;
            DisappearTimeMs = disappearTimeMs;
            Font = font;
        }
    }

    [ProtoContract]
    public class JoinServerMessage : MessageBase
    {
        [ProtoMember(201)]
        public int Delay;
        [ProtoMember(202)]
        public string Address;

        private JoinServerMessage() { }

        public JoinServerMessage(string address)
        {
            Address = address;
        }

        public JoinServerMessage(string address, int delay)
        {
            Address = address;
            Delay = delay;
        }
    }
}
