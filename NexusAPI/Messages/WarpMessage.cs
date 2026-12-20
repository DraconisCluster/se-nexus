using NexusAPI.ConfigAPI;
using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class WarpMessage : MessageBase
    {
        [ProtoMember(1)]
        public WarpData[] AllWarps { get; set; } = System.Array.Empty<WarpData>();

        [ProtoMember(2)]
        public string ActionType { get; set; } = "sync"; // sync, add, update, remove
    }

    [ProtoContract]
    public class WarpRequestMessage : MessageBase
    {
        [ProtoMember(1)]
        public string WarpID { get; set; }

        [ProtoMember(2)]
        public ulong PlayerSteamID { get; set; }

        [ProtoMember(3)]
        public long PlayerEntityID { get; set; }

        [ProtoMember(4)]
        public byte SourceServerID { get; set; }

        [ProtoMember(5)]
        public string WarpName { get; set; }
    }

    [ProtoContract]
    public class WarpResponseMessage : MessageBase
    {
        [ProtoMember(1)]
        public bool Success { get; set; }

        [ProtoMember(2)]
        public string ErrorMessage { get; set; } = "";

        [ProtoMember(3)]
        public byte TargetServerID { get; set; }

        [ProtoMember(4)]
        public double PositionX { get; set; }

        [ProtoMember(5)]
        public double PositionY { get; set; }

        [ProtoMember(6)]
        public double PositionZ { get; set; }

        [ProtoMember(7)]
        public ulong PlayerSteamID { get; set; }

        [ProtoMember(8)]
        public long PlayerEntityID { get; set; }
    }
}
