using ProtoBuf;

namespace NexusAPI.Structures
{
    [ProtoContract]
    public enum MyBlockLimitsEnabledEnum
    {
        NONE,
        GLOBALLY,
        PER_FACTION,
        PER_PLAYER
    }

}
