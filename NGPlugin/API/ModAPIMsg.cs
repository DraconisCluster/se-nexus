using NexusAPI.Networking;
using ProtoBuf;

namespace NGPlugin.API
{
    [ProtoContract]
    public class ModAPIMsg : MessageBase
    {
        [ProtoMember(10)]
        public byte fromServerID;

        [ProtoMember(20)]
        public byte toServerID;

        [ProtoMember(25)]
        public long targetModMessageID;

        [ProtoMember(30)]
        public byte[] msgData;
    }
}
