using NexusAPI.Networking;
using ProtoBuf;
using System;
using System.Collections.Generic;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class HeartBeatRequest : MessageBase
    {

        /* These are being sent from the controller */


        [ProtoMember(10, IsRequired = true)]
        public DateTime sentTime { get; set; } = DateTime.UtcNow;

        [ProtoMember(200, IsRequired = true)]
        public List<ulong> allOnlinePlayers { get; set; } = new List<ulong>();


        [ProtoMember(155, IsRequired = true)]
        public List<OnlineServer> onlineServers { get; set; } = new List<OnlineServer>();


    }
}
