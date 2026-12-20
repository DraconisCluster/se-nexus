using ProtoBuf;
using System.ComponentModel;

namespace NexusAPI.ConfigAPI
{
    [ProtoContract]
    public class ModItemData
    {
        [ProtoMember(5)] public ushort LoadOrder { get; set; }

        [ProtoMember(10)] public ulong modID { get; set; }

        [ProtoMember(15), DefaultValue("* PrivateMod *")] public string modName { get; set; } = "* PrivateMod *";

        [ProtoMember(20), DefaultValue("NewModURL")] public string modURL { get; set; } = "NewModURL";

    }




}
