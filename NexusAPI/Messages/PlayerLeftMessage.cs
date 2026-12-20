using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class PlayerLeftMessage : MessageBase
    {
        public PlayerLeftMessage() { }

        [ProtoMember(5)]
        public long Identity { get; set; }

        [ProtoMember(10)]
        public ulong SteamID { get; set; }

        [ProtoMember(15)]
        public string DisplayName { get; set; }
    }
}
