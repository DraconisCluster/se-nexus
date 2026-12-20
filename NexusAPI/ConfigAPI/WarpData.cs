using ProtoBuf;
using System.ComponentModel;

namespace NexusAPI.ConfigAPI
{
    [ProtoContract]
    public class WarpData
    {
        [ProtoMember(5), DefaultValue("New Warp")] 
        public string WarpName { get; set; } = "New Warp";

        [ProtoMember(10), DefaultValue(true)] 
        public bool IsEnabled { get; set; } = true;

        [ProtoMember(15), DefaultValue("")] 
        public string Description { get; set; } = "";

        [ProtoMember(20), DefaultValue((byte)1)] 
        public byte ServerID { get; set; } = 1;

        // Position coordinates
        [ProtoMember(25)] 
        public double PositionX { get; set; }

        [ProtoMember(30)] 
        public double PositionY { get; set; }

        [ProtoMember(35)] 
        public double PositionZ { get; set; }

        // Warp settings
        [ProtoMember(70), DefaultValue(false)]
        public bool IsPublic { get; set; } = false;

        [ProtoMember(75), DefaultValue(false)] 
        public bool RequiresPermission { get; set; } = false;

        [ProtoMember(80), DefaultValue("")] 
        public string PermissionTag { get; set; } = "";

        [ProtoMember(85), DefaultValue(0)] 
        public int CooldownSeconds { get; set; } = 0;

        [ProtoMember(90), DefaultValue("")] 
        public string CreatedBy { get; set; } = "";

        [ProtoMember(95)] 
        public long CreatedTicks { get; set; }

        [ProtoMember(100)] 
        public long LastModifiedTicks { get; set; }

        // Unique ID for warp
        [ProtoMember(105)] 
        public string WarpID { get; set; } = System.Guid.NewGuid().ToString();
    }
}
