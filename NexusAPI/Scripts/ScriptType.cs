using NexusAPI.Attributes;
using System;

namespace NexusAPI.Scripts
{
    [Flags]

    public enum ScriptType
    {
        [Display("None", "No Valid Script Methods")]
        None = 0,

        [Display("DiscordLink", "On D-Link Command")]
        DiscordLink = 1 << 0,

        [Display("InboundGate", "On Entity Entered Gate")]
        InboundGate = 1 << 1,

        [Display("OutboundGate", "On Entity Exiting Gate")]
        OutboundGate = 1 << 2,

        [Display("OutboundSpawnpad", "On Target Server Spawn")]
        OutboundSpawnpad = 1 << 3,


        [Display("NexusButtonAction", "On Target Server Spawn")]
        NexusButtonAction = 1 << 4,

        [Display("InboundSpawnPad_Pre", "On SpawnPad Server Before Processing")]
        InboundSpawnPad_Pre = 1 << 5,

        [Display("InboundSpawnPad_Post", "On SpawnPad Server Post Processing")]
        InboundSpawnPad_Post = 1 << 6,


        [Display("CanGridsSwitchSector", "On SpawnPad Server Post Processing")]
        CanGridsSwitchSector = 1 << 7,

        [Display("CanGridsJumpSector", "On SpawnPad Server Post Processing")]
        CanGridsJumpSector = 1 << 8,

        [Display("OnPlayerJoin", "On SpawnPad Server Post Processing")]
        OnPlayerJoin = 1 << 9,

        [Display("OnPlayerLeft", "On SpawnPad Server Post Processing")]
        OnPlayerLeft = 1 << 10,
    }
}
