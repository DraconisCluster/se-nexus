using NexusAPI.Messages;
using ProtoBuf;
using System.Collections.Generic;

namespace NGPlugin.Messages
{
    [ProtoContract]
    public class OnlinePlayerData
    {
        [ProtoMember(10, IsRequired = true)]
        public List<OnlinePlayer> OnlinePlayers = new List<OnlinePlayer>();

        [ProtoMember(12)]
        public int currentServerID;
    }
}
