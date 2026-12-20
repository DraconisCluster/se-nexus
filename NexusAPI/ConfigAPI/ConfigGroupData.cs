using NexusAPI.Structures;
using ProtoBuf;
using System;
using System.ComponentModel;

namespace NexusAPI.ConfigAPI
{
    [ProtoContract]
    public class ConfigGroupData : SharedViewModel
    {
        public ConfigGroupData() 
        { 
            this.GameSettings.ParentModel = this;
        }




        [ProtoMember(5), DefaultValue("New ConfigGroup")] public string GroupName { get; set; } = "New ConfigGroup";
        [ProtoMember(10, IsRequired = true)] public ModItemData[] ConfiguredMods { get; set; } = Array.Empty<ModItemData>();
        [ProtoMember(15, IsRequired = true)] public GameSessionSettings GameSettings { get; set; } = new GameSessionSettings();
        [ProtoMember(20, IsRequired = true)] public PluginItemData[] SelectedTorchPlugins { get; set; } = Array.Empty<PluginItemData>();
        [ProtoMember(25)] public ushort ID { get; set; }

        // TODO: These discord properties are not assigned by the controller
        [ProtoMember(30)] public ulong DiscordGlobalChatID { get; set; }
        [ProtoMember(35)] public ulong DiscordAdminChatID { get; set; }



        [ProtoMember(40)] public bool AutoStart { get; set; }
        [ProtoMember(45), DefaultValue(true)] public bool RestartOnCrash { get; set; } = true;
        [ProtoMember(50)] public bool EnableWhitelist { get; set; }
        [ProtoMember(55), DefaultValue(true)] public bool GetAutoUpdates { get; set; } = true;
        [ProtoMember(56), DefaultValue(true)] public bool GetPluginUpdates { get; set; } = true;
        [ProtoMember(60), DefaultValue("A Nexus Cluster")] public string ServerDescription { get; set; } = "A Nexus Cluster";
        [ProtoMember(65), DefaultValue("Thanks for playing :)")] public string Motd { get; set; } = "Thanks for playing :)";
        [ProtoMember(70), DefaultValue("Welcome {PLAYERNAME}")] public string MotdTitle { get; set; } = "Welcome {PLAYERNAME}";



        [ProtoMember(100), DefaultValue(true)] public bool AllowInboundNPCs { get; set; } = true;
        [ProtoMember(105), DefaultValue(true)] public bool AllowOutboundNPCs { get; set; } = true;
        [ProtoMember(110), DefaultValue(true)] public bool ChatSyncEnabled { get; set; } = true;
        [ProtoMember(115), DefaultValue(true)] public bool RespawnSyncEnabled { get; set; } = true;
        [ProtoMember(120), DefaultValue(true)] public bool RespawnShare { get; set; } = true;
        [ProtoMember(125), DefaultValue(true)] public bool JumpWithSuits { get; set; } = true;
        [ProtoMember(126), DefaultValue(true)] public bool UseServerAbbreviations { get; set; } = true;
        [ProtoMember(127), DefaultValue(true)] public bool EnabledSunRotationSync { get; set; } = true;
        [ProtoMember(128), DefaultValue(true)] public bool EnableGlobalChatLocation { get; set; } = true;

        [ProtoMember(129), DefaultValue(10000)] public double ClientBorderRaycastDistance { get; set; } = 10000;

    }




}
