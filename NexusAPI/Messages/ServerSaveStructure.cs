using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class ServerSaveStructure : MessageBase
    {
        public ServerSaveStructure() { }

        [ProtoMember(1)]
        public byte[] SaveData;


        [ProtoMember(2)]
        public bool EmptySave;


        [ProtoMember(5)]
        public bool RequestingSave;

    }
}
