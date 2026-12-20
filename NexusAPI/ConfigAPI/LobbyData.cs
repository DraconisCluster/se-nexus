using ProtoBuf;

[ProtoContract]
public class LobbyData
{
    [ProtoMember(5)] public byte ServerID { get; set; }

    [ProtoMember(10)] public byte ForClusterID { get; set; }
}