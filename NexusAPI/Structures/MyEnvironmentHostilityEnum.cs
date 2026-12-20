using ProtoBuf;

namespace NexusAPI.Structures
{
    [ProtoContract]
    public enum MyEnvironmentHostilityEnum
    {
        SAFE,
        NORMAL,
        CATACLYSM,
        CATACLYSM_UNREAL
    }
}
