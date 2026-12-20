using NexusAPI.Networking;
using ProtoBuf;
using System;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class PlayerJoinedMessage : MessageBase
    {
        public PlayerJoinedMessage() { }


        [ProtoMember(5)]
        public long Identity { get; set; }

        [ProtoMember(10)]
        public ulong SteamID { get; set; }

        [ProtoMember(15)]
        public string DisplayName { get; set; }

        [ProtoMember(20)]
        public DateTime JoinDate { get; set; }



    }
}
