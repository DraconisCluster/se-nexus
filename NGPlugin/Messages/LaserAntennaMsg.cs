using NexusAPI.Networking;
using NexusAPI.Structures;
using ProtoBuf;
using Sandbox.ModAPI.Ingame;
using System.ComponentModel;
using VRageMath;

namespace NGPlugin.Messages
{
    [ProtoContract]
    public class LaserAntennaMsg : MessageBase
    {
        [ProtoMember(5)]
        public bool IsSignalMessage = false;

        [ProtoMember(6)]
        public int ChannelId;

        [ProtoMember(10)]
        public string ControllerName = string.Empty;

        [ProtoMember(20)]
        public string Message = string.Empty;

        [ProtoMember(21)]
        public string AuthorName;

        [ProtoMember(22)]
        public ulong? SenderID;

        [ProtoMember(23)]
        public Color? TextColor;

        [ProtoMember(24)]
        public BroadcastTarget target;

        [ProtoMember(25)]
        public long SenderOwnerID;

        [ProtoMember(30)]
        [DefaultValue(0)]
        public long FromEntityId = 0;

        [ProtoMember(40)]
        public Vector3D SenderPosition = new Vector3D();

        [ProtoMember(50)]
        public Vector3D TargetPosition = new Vector3D();


        [ProtoMember(60)]
        [DefaultValue(0)]
        public byte OriginServerId = 0;







        public LaserAntennaMsg() { }

        public void SendMessage(byte TargetServerId)
        {


            Publish(MessageType.NexusLaserAntenna, TargetServerId);
        }



        

    }
}
