using ProtoBuf;
using VRageMath;
using static SpaceEngineers.Game.World.MySpaceRespawnComponent;

namespace NGPlugin.Messages
{
    [ProtoContract]
    public struct RespawnPointInfo
    {
        [ProtoMember(1)]
        public long MedicalRoomId;
        [ProtoMember(2)]
        public long MedicalRoomGridId;
        [ProtoMember(3)]
        public string MedicalRoomName;
        [ProtoMember(4)]
        public float OxygenLevel;
        [ProtoMember(5)]
        public long OwnerId;
        [ProtoMember(6)]
        public Vector3D PrefferedCameraPosition;
        [ProtoMember(7)]
        public Vector3D MedicalRoomPosition;
        [ProtoMember(8)]
        public Vector3D MedicalRoomUp;
        [ProtoMember(9)]
        public Vector3 MedicalRoomVelocity;

        [ProtoMember(10)]
        public byte OnServerID;

        public RespawnPointInfo(MyRespawnPointInfo NonSerializableList, string MedicalRoomName, bool SkipVectors, byte ServerID)
        {
            this.MedicalRoomId = NonSerializableList.MedicalRoomId;
            this.MedicalRoomGridId = NonSerializableList.MedicalRoomGridId;
            this.MedicalRoomName = MedicalRoomName;
            this.OxygenLevel = NonSerializableList.OxygenLevel;
            this.OwnerId = NonSerializableList.OwnerId;
            this.PrefferedCameraPosition = NonSerializableList.PrefferedCameraPosition;
            this.MedicalRoomPosition = NonSerializableList.MedicalRoomPosition;
            this.MedicalRoomUp = NonSerializableList.MedicalRoomUp;
            this.MedicalRoomVelocity = NonSerializableList.MedicalRoomVelocity;
            this.OnServerID = ServerID;
        }

        public bool Equals(RespawnPointInfo Point) => Point.MedicalRoomId == MedicalRoomId && Point.MedicalRoomGridId == MedicalRoomGridId;
        public bool Equals(MyRespawnPointInfo Point) => Point.MedicalRoomId == MedicalRoomId && Point.MedicalRoomGridId == MedicalRoomGridId;
    }

}
