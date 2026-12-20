using NexusAPI.Networking;
using ProtoBuf;
using System;
using System.Collections.Generic;

namespace NexusAPI.Messages
{

    [ProtoContract]
    public class CommandQueueRequest : MessageBase
    {
        public CommandQueueRequest() { }

        [ProtoMember(10)]
        public DateTime serverStartedLoading;

        [ProtoMember(15, IsRequired = true)]
        public List<Msg> msgQueue = new List<Msg>();


    }
}
