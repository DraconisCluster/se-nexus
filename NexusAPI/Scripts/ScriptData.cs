using ProtoBuf;
using System;

namespace NexusAPI.Scripts
{
    [ProtoContract]
    public class ScriptData
    {

        [ProtoMember(10)]
        public string ScriptName { get; set; }

        [ProtoMember(30)]
        public byte[] CompressedData { get; set; }

        [ProtoMember(40)]
        public DateTime LastUpdate { get; set; }

        public ScriptData()
        {

        }

    }
}
