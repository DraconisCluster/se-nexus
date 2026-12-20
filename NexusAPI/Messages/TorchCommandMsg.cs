using NexusAPI.Networking;
using NLog;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class TorchCommandMsg : MessageBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        [ProtoMember(1)]
        public bool Successful { get; set; }

        [ProtoMember(2)]
        public string ErrorMessage { get; set; }

        [ProtoMember(3)]
        public string TorchCommand { get; set; }

        [ProtoMember(4)]
        public string Response { get; set; }






        [ProtoMember(10)]
        public ulong RequesterID  { get; set; }

        [ProtoMember(11)]
        public string RequesterName { get; set; }

        [ProtoMember(15)]
        public ulong Channel { get; set; }




        public TorchCommandMsg() { }

        public TorchCommandMsg(string command) 
        { 
            this.TorchCommand = command;
        }

        public void SetDiscordCommandParameters(ulong requester, ulong channel)
        {
            this.RequesterID = requester;
            this.Channel = channel;
        }

        public void UpdateMessage(string message)
        {
            Response = message;
        }

        public void PublishToController()
        {
            Publish(NexusAPI.Structures.MessageType.TorchCommand, 1);
        }

    }
}
