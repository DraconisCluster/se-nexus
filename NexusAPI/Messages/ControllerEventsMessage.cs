using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class ControllerEventsMessage : MessageBase
    {
        public enum ControllerEventMessageType
        {
            HealthCheck
        }



        [ProtoMember(10)]
        public ControllerEventMessageType messageType;


    


    }
}
