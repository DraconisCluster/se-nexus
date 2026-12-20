using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class ReqRepConfirmationMessage : MessageBase
    {
        [ProtoMember(5)]
        public bool MessageProcessed { get; set; }

        [ProtoMember(10)]
        public string MessageDetails { get; set; }

        public ReqRepConfirmationMessage() { }

        public ReqRepConfirmationMessage(bool messageProcessed, string messageDetails)
        {
            MessageProcessed = messageProcessed;
            MessageDetails = messageDetails;
        }   
    }
}
