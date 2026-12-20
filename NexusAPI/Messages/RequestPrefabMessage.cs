using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class RequestPrefabMessage : MessageBase
    {

        [ProtoMember(5)]
        public string PrefabName { get; set; }


        [ProtoMember(15)]
        public byte[] CompressedPrefabXML;

        public RequestPrefabMessage() { }

        public RequestPrefabMessage(string PrefabName)
        {
            this.PrefabName = PrefabName;
        }



    }
}
