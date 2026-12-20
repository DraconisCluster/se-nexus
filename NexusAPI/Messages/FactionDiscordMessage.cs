using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class FactionDiscordMessage : MessageBase
    {
        public enum MessageType
        {
            ChatLinkRequest,
            ListMembers,
            PromoteMember,
            DemoteMember,
            KickMember
        }


        [ProtoMember(5)]
        public MessageType MsgType { get; set; }

        [ProtoMember(10)]
        public ulong SteamID { get; set; }

        [ProtoMember(15)]
        public bool Success { get; set; }

        [ProtoMember(20)]
        public string Response { get; set; }

        [ProtoMember(25)]
        public string FactionTag { get; set; }

        [ProtoMember(30)]
        public string FactionName { get; set; }

        [ProtoMember(35)]
        public long FactionID { get; set; }

        [ProtoMember(40)]
        public ulong TargetSteamID { get; set; }

        public FactionDiscordMessage() { }

        public FactionDiscordMessage(MessageType type) { this.MsgType = type; }


    }
}
