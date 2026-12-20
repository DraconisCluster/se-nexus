using ProtoBuf;

namespace NexusAPI.Structures
{
    [ProtoContract]
    public enum MyOnlineEnum
    {
        OFFLINE,
        PUBLIC,
        FRIENDS,
        PRIVATE
    }
}
