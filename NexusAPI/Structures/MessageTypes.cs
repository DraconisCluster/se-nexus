
namespace NexusAPI.Structures
{
    public enum MessageType : ushort
    {
        HeartBeatRequest,
        SavePublished,
        JoinEvent,
        ChatSync,
        TorchCommand,
        EconSync,
        IdentitySync,
        FactionSync,
        ReputationSync,
        ProgressionSync,
        ScriptMessage,
        RoleSync,
        SavePlayerMetaData,
        GridTransport,
        CharacterTransport,
        PlayerTransport,
        GateSync,
        RespawnLocationSync,
        SunRotationSync,
        SeamlessWorldRequest, //Eventually be a net Req/Rep?
        ModAPISync,
        RequestReplyChannel,
        PlayerLeftEvent,
        NexusLaserAntenna,
        ControllerDataAPI,
        WarpMessage
    }
}
