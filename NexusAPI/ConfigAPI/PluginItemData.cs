using ProtoBuf;
using System;
using System.ComponentModel;

namespace NexusAPI.ConfigAPI
{
    [ProtoContract]
    public class PluginItemData
    {
        [ProtoMember(5)] public Guid PluginGUID { get; set; }

        [ProtoMember(10), DefaultValue("NewPlugin")] public string PluginName { get; set; } = "NewPlugin";
    }




}
