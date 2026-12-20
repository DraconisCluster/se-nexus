using NexusAPI.ConfigAPI;
using NexusAPI.Networking;
using ProtoBuf;
using System;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class GateUpdateMessage : MessageBase
    {
        [ProtoMember(1)]
        public GateData[] allGates = Array.Empty<GateData>();

    }
}
