using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class DLinkMessage : MessageBase
    {

        public enum DLinkMessageType
        {
            dLink,
            dFaction
        }


        public DLinkMessage() { }

        [ProtoMember(1)]
        public ulong steamID { get; set; }


        [ProtoMember(2)]
        public int passKey { get; set; }


        [ProtoMember(3)]
        public string response { get; set; }


        [ProtoMember(4)]
        public DLinkMessageType messageType { get; set; }


        [ProtoMember(10)]
        public long factionID { get; set; }


        [ProtoMember(12)]
        public string factionTag { get; set; }
    }
}
