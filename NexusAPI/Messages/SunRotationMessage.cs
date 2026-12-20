using NexusAPI.Networking;
using ProtoBuf;
using System.Collections.Generic;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class SunRotationMessage : MessageBase
    {
        [ProtoContract]
        public struct SunTime
        {
            [ProtoMember(1)]
            public readonly int DayTick;

            [ProtoMember(2)]
            public readonly float DayInterval;

            [ProtoMember(3)]
            public readonly int groupID;



            public SunTime(int DayTick, float DayInterval, int groupID)
            {
                this.DayTick = DayTick;
                this.DayInterval = DayInterval;
                this.groupID = groupID;
            }

        }


        [ProtoMember(5)]
        public List<SunTime> ConfigGroupTime { get; private set; }


        public SunRotationMessage(List<SunTime> allTimes)
        {
            this.ConfigGroupTime = allTimes;
        }


        public SunRotationMessage() { }


    }
}
