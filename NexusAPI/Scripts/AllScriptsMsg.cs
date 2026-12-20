using NexusAPI.Networking;
using ProtoBuf;
using System.Collections.Generic;

namespace NexusAPI.Scripts
{
    [ProtoContract]
    public class AllScriptsMsg : MessageBase
    {

        [ProtoMember(10, IsRequired = true)]
        public List<ScriptData> compiledScripts = new List<ScriptData>();

        public AllScriptsMsg() { }

    }
}
