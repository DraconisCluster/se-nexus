using NexusAPI.Attributes;
using ProtoBuf;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace NexusAPI.Structures
{
    [ProtoContract]
    [XmlType("MyObjectBuilder_SessionSettings")]
    [XmlRoot("Settings")]
    public class GameSessionSettings : SharedViewModel
    {
        public GameSessionSettings() 
        {
            BlockTypeLimits.ParentModel = this;
        }


        [ProtoMember(1), System.ComponentModel.DefaultValue(MyGameModeEnum.Survival)]
        [Display(Name = "Game Mode", Description = "The type of the game mode.")]
        [Category("Others")]
        public MyGameModeEnum GameMode { get => _GameMode; set => SetValue(ref _GameMode, value); }
        private MyGameModeEnum _GameMode = MyGameModeEnum.Survival;

        [ProtoMember(3)]
        [Display(Name = "Characters Inventory Size", Description = "The multiplier for inventory size for the characters.")]
        [Category("Multipliers")]
        [Range(1, 100)]
        public float InventorySizeMultiplier { get => _InventorySizeMultiplier; set => SetValue(ref _InventorySizeMultiplier, value); }
        private float _InventorySizeMultiplier;

        [ProtoMember(5), System.ComponentModel.DefaultValue(1f)]
        [Display(Name = "Blocks Inventory Size", Description = "The multiplier for inventory size for the blocks.")]
        [Category("Multipliers")]
        [Range(1, 100)]
        public float BlocksInventorySizeMultiplier { get => _BlocksInventorySizeMultiplier; set => SetValue(ref _BlocksInventorySizeMultiplier, value); }
        private float _BlocksInventorySizeMultiplier = 1f;

        [ProtoMember(7), System.ComponentModel.DefaultValue(3f)]
        [Display(Name = "Assembler Speed", Description = "The multiplier for assembler speed.")]
        [Category("Multipliers")]
        [Range(1, 100)]
        public float AssemblerSpeedMultiplier { get => _AssemblerSpeedMultiplier; set => SetValue(ref _AssemblerSpeedMultiplier, value); }
        private float _AssemblerSpeedMultiplier = 3f;

        [ProtoMember(9), System.ComponentModel.DefaultValue(3f)]
        [Display(Name = "Assembler Efficiency", Description = "The multiplier for assembler efficiency.")]
        [Category("Multipliers")]
        [Range(1, 100)]
        public float AssemblerEfficiencyMultiplier { get => _AssemblerEfficiencyMultiplier; set => SetValue(ref _AssemblerEfficiencyMultiplier, value); }
        private float _AssemblerEfficiencyMultiplier = 3f;

        [ProtoMember(11), System.ComponentModel.DefaultValue(3f)]
        [Display(Name = "Refinery Speed", Description = "The multiplier for refinery speed.")]
        [Category("Multipliers")]
        [Range(1, 100)]
        public float RefinerySpeedMultiplier { get => _RefinerySpeedMultiplier; set => SetValue(ref _RefinerySpeedMultiplier, value); }
        private float _RefinerySpeedMultiplier = 3f;


        [ProtoMember(13), System.ComponentModel.DefaultValue(MyOnlineEnum.PUBLIC)]
        [Display(Name = "OnlineMode", Description = "Sets the Online mode for the server.")]
        [Category("Players")]
        public MyOnlineEnum OnlineMode { get => _OnlineMode; set => SetValue(ref _OnlineMode, value); }
        private MyOnlineEnum _OnlineMode = MyOnlineEnum.PUBLIC;





        [ProtoMember(15), System.ComponentModel.DefaultValue((short)32)]
        [Display(Name = "Max Players", Description = "The maximum number of connected players.")]
        [Category("Players")]
        [Range(2, 128)]
        public short MaxPlayers { get => _MaxPlayers; set => SetValue(ref _MaxPlayers, value); }
        private short _MaxPlayers  = 32;

        [ProtoMember(17), System.ComponentModel.DefaultValue((short)100)]
        [Display(Name = "Max Floating Objects", Description = "The maximum number of existing floating objects.")]
        [Range(2, 1024)]
        [Category("Environment")]
        public short MaxFloatingObjects { get => _MaxFloatingObjects; set => SetValue(ref _MaxFloatingObjects, value); }
        private short _MaxFloatingObjects = 100;

        [ProtoMember(18), System.ComponentModel.DefaultValue(32)]
        [Display(Name = "Bot Limit", Description = "Maximum number of organic bots in the world")]
        [Category("Environment")]
        [Range(16, 1024)]
        public int TotalBotLimit { get => _TotalBotLimit; set => SetValue(ref _TotalBotLimit, value); }
        private int _TotalBotLimit = 32;

        [ProtoMember(19), System.ComponentModel.DefaultValue(5)]
        [Display(Name = "Max Backup Saves", Description = "The maximum number of backup saves.")]
        [Range(0, 1000)]
        [Category("Others")]
        public short MaxBackupSaves { get => _MaxBackupSaves; set => SetValue(ref _MaxBackupSaves, value); }
        private short _MaxBackupSaves = 5;

        [ProtoMember(21), System.ComponentModel.DefaultValue(50000)]
        [Display(Name = "Max Grid Blocks", Description = "The maximum number of blocks in one grid.")]
        [Range(0, int.MaxValue)]
        [Category("Block Limits")]
        public int MaxGridSize { get => _MaxGridSize; set => SetValue(ref _MaxGridSize, value); }
        private int _MaxGridSize = 50000;

        [ProtoMember(23), System.ComponentModel.DefaultValue(100000)]
        [Display(Name = "Max Blocks per Player", Description = "The maximum number of blocks per player.")]
        [Range(0, int.MaxValue)]
        [Category("Block Limits")]
        public int MaxBlocksPerPlayer { get => _MaxBlocksPerPlayer; set => SetValue(ref _MaxBlocksPerPlayer, value); }
        private int _MaxBlocksPerPlayer = 100000;

        [ProtoMember(25), System.ComponentModel.DefaultValue(600000)]
        [Display(Name = "World PCU", Description = "The total number of Performance Cost Units in the world.")]
        [Range(0, int.MaxValue)]
        [Category("Block Limits")]
        public int TotalPCU { get => _TotalPCU; set => SetValue(ref _TotalPCU, value); }
        private int _TotalPCU = 600000;

        [ProtoMember(27), System.ComponentModel.DefaultValue(50000)]
        [Display(Name = "Pirate PCU", Description = "Number of Performance Cost Units allocated for pirate faction.")]
        [Range(0, int.MaxValue)]
        [Category("Block Limits")]
        public int PiratePCU { get => _PiratePCU; set => SetValue(ref _PiratePCU, value); }
        private int _PiratePCU = 50000;

        [ProtoMember(29), System.ComponentModel.DefaultValue(0)]
        [Display(Name = "Max Factions Count", Description = "The maximum number of existing factions in the world.")]
        [Range(0, int.MaxValue)]
        [Category("Block Limits")]
        public int MaxFactionsCount { get => _MaxFactionsCount; set => SetValue(ref _MaxFactionsCount, value); }
        private int _MaxFactionsCount = 0;

        [ProtoMember(31), System.ComponentModel.DefaultValue(MyBlockLimitsEnabledEnum.PER_PLAYER)]
        [Display(Name = "Block Limits Mode", Description = "Defines block limits mode.")]
        [Category("Block Limits")]
        public MyBlockLimitsEnabledEnum BlockLimitsEnabled { get => _BlockLimitsEnabled; set => SetValue(ref _BlockLimitsEnabled, value); }
        private MyBlockLimitsEnabledEnum _BlockLimitsEnabled = MyBlockLimitsEnabledEnum.PER_PLAYER;


        [ProtoMember(33), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Remote Grid Removal", Description = "Enables possibility to remove grid remotely from the world by an author.")]
        [Category("Others")]
        public bool EnableRemoteBlockRemoval { get => _EnableRemoteBlockRemoval; set => SetValue(ref _EnableRemoteBlockRemoval, value); }
        private bool _EnableRemoteBlockRemoval = true;

        [ProtoMember(35), System.ComponentModel.DefaultValue(MyEnvironmentHostilityEnum.NORMAL)]
        [Display(Name = "Environment Hostility", Description = "Defines hostility of the environment.")]
        [Category("Environment")]
        public MyEnvironmentHostilityEnum EnvironmentHostility { get => _EnvironmentHostility; set => SetValue(ref _EnvironmentHostility, value); }
        private MyEnvironmentHostilityEnum _EnvironmentHostility = MyEnvironmentHostilityEnum.NORMAL;

        [ProtoMember(37), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Auto Healing", Description = "Auto-healing heals players only in oxygen environments and during periods of not taking damage.")]
        [Category("Players")]
        public bool AutoHealing { get => _AutoHealing; set => SetValue(ref _AutoHealing, value); }
        private bool _AutoHealing = true;

        [ProtoMember(39), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Copy & Paste", Description = "Enables copy and paste feature.")]
        [Category("Players")]
        public bool EnableCopyPaste { get => _EnableCopyPaste; set => SetValue(ref _EnableCopyPaste, value); }
        private bool _EnableCopyPaste = true;

        [ProtoMember(41), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Weapons", Description = "Enables weapons.")]
        [Category("Others")]
        public bool WeaponsEnabled { get => _WeaponsEnabled; set => SetValue(ref _WeaponsEnabled, value); }
        private bool _WeaponsEnabled = true;

        [ProtoMember(43), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Show Player Names on HUD", Description = "")]
        [Category("Players")]
        public bool ShowPlayerNamesOnHud { get => _ShowPlayerNamesOnHud; set => SetValue(ref _ShowPlayerNamesOnHud, value); }
        private bool _ShowPlayerNamesOnHud = true;

        [ProtoMember(45), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Thruster Damage", Description = "Enables thruster damage.")]
        [Category("Others")]
        public bool ThrusterDamage { get => _ThrusterDamage; set => SetValue(ref _ThrusterDamage, value); }
        private bool _ThrusterDamage = true;

        [ProtoMember(47), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Cargo Ships", Description = "Enables spawning of cargo ships.")]
        [Category("NPCs")]
        public bool CargoShipsEnabled { get => _CargoShipsEnabled; set => SetValue(ref _CargoShipsEnabled, value); }
        private bool _CargoShipsEnabled = true;

        [ProtoMember(49), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Spectator Camera", Description = "Enables spectator camera.")]
        [Category("Others")]
        public bool EnableSpectator { get => _EnableSpectator; set => SetValue(ref _EnableSpectator, value); }
        private bool _EnableSpectator = false;

        [ProtoMember(51), System.ComponentModel.DefaultValue(0)]
        [Display(Name = "World Size [km]", Description = "Defines the size of the world.")]
        [Category("Environment")]
        [Range(0, int.MaxValue)]
        public int WorldSizeKm { get => _WorldSizeKm; set => SetValue(ref _WorldSizeKm, value); }
        private int _WorldSizeKm = 0;

        [ProtoMember(53), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Remove Respawn Ships on Logoff", Description = "When enabled respawn ship is removed after player logout.")]
        [Category("Others")]
        public bool RespawnShipDelete { get => _RespawnShipDelete; set => SetValue(ref _RespawnShipDelete, value); }
        private bool _RespawnShipDelete = false;

        [ProtoMember(55), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Reset Ownership", Description = "")]
        [Category("Players")]
        public bool ResetOwnership { get => _ResetOwnership; set => SetValue(ref _ResetOwnership, value); }
        private bool _ResetOwnership = false;

        [ProtoMember(57), System.ComponentModel.DefaultValue(2f)]
        [Display(Name = "Welder Speed", Description = "The multiplier for welder speed.")]
        [Category("Multipliers")]
        [Range(0, 100)]
        public float WelderSpeedMultiplier { get => _WelderSpeedMultiplier; set => SetValue(ref _WelderSpeedMultiplier, value); }
        private float _WelderSpeedMultiplier = 2f;

        [ProtoMember(59), System.ComponentModel.DefaultValue(2f)]
        [Display(Name = "Grinder Speed", Description = "The multiplier for grinder speed.")]
        [Category("Multipliers")]
        [Range(0, 100)]
        public float GrinderSpeedMultiplier { get => _GrinderSpeedMultiplier; set => SetValue(ref _GrinderSpeedMultiplier, value); }
        private float _GrinderSpeedMultiplier  = 2f;

        [ProtoMember(61), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Realistic Sound", Description = "Enables realistic sounds.")]
        [Category("Environment")]
        public bool RealisticSound { get => _RealisticSound; set => SetValue(ref _RealisticSound, value); }
        private bool _RealisticSound = false;

        [ProtoMember(63), System.ComponentModel.DefaultValue(0.33f)]
        [Display(Name = "Hacking Speed", Description = "The multiplier for hacking speed.")]
        [Category("Multipliers")]
        [Range(0, 100)]
        public float HackSpeedMultiplier { get => _HackSpeedMultiplier; set => SetValue(ref _HackSpeedMultiplier, value); }
        private float _HackSpeedMultiplier = 0.33f;

        [ProtoMember(65), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Permanent Death", Description = "Enables permanent death.")]
        [Category("Players")]
        public bool? PermanentDeath { get => _PermanentDeath; set => SetValue(ref _PermanentDeath, value); }
        private bool? _PermanentDeath = false;

        [ProtoMember(67), System.ComponentModel.DefaultValue(5u)]
        [Display(Name = "Autosave Interval [mins]", Description = "Defines autosave interval.")]
        [Category("Others")]
        [Range(0.0, 4294967295.0)]
        public uint AutoSaveInMinutes { get => _AutoSaveInMinutes; set => SetValue(ref _AutoSaveInMinutes, value); }
        private uint _AutoSaveInMinutes = 5u;

        [ProtoMember(69), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Saving from Menu", Description = "Enables saving from the menu.")]
        [Category("Others")]
        public bool EnableSaving { get => _EnableSaving; set => SetValue(ref _EnableSaving, value); }
        private bool _EnableSaving = true;

        [ProtoMember(71), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Infinite Ammunition in Survival", Description = "Enables infinite ammunition in survival game mode.")]
        [Category("Others")]
        public bool InfiniteAmmo { get => _InfiniteAmmo; set => SetValue(ref _InfiniteAmmo, value); }
        private bool _InfiniteAmmo = false;

        [ProtoMember(73), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Drop Containers", Description = "Enables drop containers (unknown signals).")]
        [Category("Others")]
        public bool EnableContainerDrops { get => _EnableContainerDrops; set => SetValue(ref _EnableContainerDrops, value); }
        private bool _EnableContainerDrops = true;

        [ProtoMember(75), System.ComponentModel.DefaultValue(5f)]
        [Display(Name = "Respawn Ship Time Multiplier", Description = "The multiplier for respawn ship timer.")]
        [Category("Players")]
        [Range(0, 100)]
        public float SpawnShipTimeMultiplier { get => _SpawnShipTimeMultiplier; set => SetValue(ref _SpawnShipTimeMultiplier, value); }
        private float _SpawnShipTimeMultiplier = 5;

        [ProtoMember(77), System.ComponentModel.DefaultValue(0.2f)]
        [Display(Name = "Procedural Density", Description = "Defines density of the procedurally generated content.")]
        [Category("Environment")]
        [Range(0, 1)]
        public float ProceduralDensity { get => _ProceduralDensity; set => SetValue(ref _ProceduralDensity, value); }
        private float _ProceduralDensity = 0.2f;

        [ProtoMember(79), System.ComponentModel.DefaultValue(87654321)]
        [Display(Name = "Procedural Seed", Description = "Defines unique starting seed for the procedurally generated content.")]
        [Category("Environment")]
        [Range(int.MinValue, int.MaxValue)]
        public int ProceduralSeed { get => _ProceduralSeed; set => SetValue(ref _ProceduralSeed, value); }
        private int _ProceduralSeed = 87654321;

        [ProtoMember(81), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Destructible Blocks", Description = "Enables destruction feature for the blocks.")]
        [Category("Environment")]
        public bool DestructibleBlocks { get => _DestructibleBlocks; set => SetValue(ref _DestructibleBlocks, value); }
        private bool _DestructibleBlocks = true;

        [ProtoMember(83), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Ingame Scripts", Description = "Enables in game scripts.")]
        [Category("Others")]
        public bool EnableIngameScripts { get => _EnableIngameScripts; set => SetValue(ref _EnableIngameScripts, value); }
        private bool _EnableIngameScripts = true;

        [ProtoMember(85), System.ComponentModel.DefaultValue(15000)]
        [Display(Name = "View Distance")]
        [Category("Environment")]
        [Range(5, 50000)]
        public int ViewDistance { get => _ViewDistance; set => SetValue(ref _ViewDistance, value); }
        private int _ViewDistance = 15000;

        [ProtoMember(87), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Tool Shake", Description = "Enables tool shake feature.")]
        [Category("Players")]
        public bool EnableToolShake { get => _EnableToolShake; set => SetValue(ref _EnableToolShake, value); }
        private bool _EnableToolShake = false;

        [ProtoMember(89), System.ComponentModel.DefaultValue(4)]
        [Display(Name = "Voxel Generator Version", Description = "")]
        [Category("Environment")]
        [Range(0, 100)]
        public int VoxelGeneratorVersion { get => _VoxelGeneratorVersion; set => SetValue(ref _VoxelGeneratorVersion, value); }
        private int _VoxelGeneratorVersion = 4;

        [ProtoMember(91), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Oxygen", Description = "Enables oxygen in the world.")]
        [Category("Environment")]
        public bool EnableOxygen { get => _EnableOxygen; set => SetValue(ref _EnableOxygen, value); }
        private bool _EnableOxygen = true;

        [ProtoMember(93), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Airtightness", Description = "Enables airtightness in the world.")]
        [Category("Environment")]
        public bool EnableOxygenPressurization { get => _EnableOxygenPressurization; set => SetValue(ref _EnableOxygenPressurization, value); }
        private bool _EnableOxygenPressurization = true;

        [ProtoMember(95), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable 3rd Person Camera", Description = "Enables 3rd person camera.")]
        [Category("Players")]
        public bool Enable3rdPersonView { get => _Enable3rdPersonView; set => SetValue(ref _Enable3rdPersonView, value); }
        private bool _Enable3rdPersonView = true;

        [ProtoMember(97), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Encounters", Description = "Enables random encounters in the world.")]
        [Category("NPCs")]
        public bool EnableEncounters { get => _EnableEncounters; set => SetValue(ref _EnableEncounters, value); }
        private bool _EnableEncounters = true;

        [ProtoMember(99), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Convert to Station", Description = "Enables possibility of converting grid to station.")]
        [Category("Others")]
        public bool EnableConvertToStation { get => _EnableConvertToStation; set => SetValue(ref _EnableConvertToStation, value); }
        private bool _EnableConvertToStation = true;

        [ProtoMember(101), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Unsupported stations", Description = "By enabling this option grids will no longer turn dynamic when disconnected from static grids.")]
        [Category("Environment")]
        public bool StationVoxelSupport { get => _StationVoxelSupport; set => SetValue(ref _StationVoxelSupport, value); }
        private bool _StationVoxelSupport = false;

        [ProtoMember(103), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Sun Rotation", Description = "Enables sun rotation.")]
        [Category("Environment")]
        public bool EnableSunRotation { get => _EnableSunRotation; set => SetValue(ref _EnableSunRotation, value); }
        private bool _EnableSunRotation = true;

        [ProtoMember(105), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Respawn Ships", Description = "Enables respawn ships.")]
        [Category("Others")]
        public bool EnableRespawnShips { get => _EnableRespawnShips; set => SetValue(ref _EnableRespawnShips, value); }
        private bool _EnableRespawnShips = true;

        [ProtoMember(113), System.ComponentModel.DefaultValue(8)]
        [Display(Name = "Physics Iterations", Description = "")]
        [Category("Environment")]
        [Range(2, 32)]
        public int PhysicsIterations { get => _PhysicsIterations; set => SetValue(ref _PhysicsIterations, value); }
        private int _PhysicsIterations = 8;

        [ProtoMember(115), System.ComponentModel.DefaultValue(120f)]
        [Display(Name = "Sun Rotation Interval", Description = "Defines interval of one rotation of the sun.")]
        [Category("Environment")]
        [Range(0, 1440)]
        public float SunRotationIntervalMinutes { get => _SunRotationIntervalMinutes; set => SetValue(ref _SunRotationIntervalMinutes, value); }
        private float _SunRotationIntervalMinutes = 120f;

        [ProtoMember(117), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Jetpack", Description = "Enables jetpack.")]
        [Category("Players")]
        public bool EnableJetpack { get => _EnableJetpack; set => SetValue(ref _EnableJetpack, value); }
        private bool _EnableJetpack = true;

        [ProtoMember(119), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Spawn with Tools", Description = "Enables spawning with tools in the inventory.")]
        [Category("Players")]
        public bool SpawnWithTools { get => _SpawnWithTools; set => SetValue(ref _SpawnWithTools, value); }
        private bool _SpawnWithTools = true;


        [ProtoMember(123), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Voxel Destruction", Description = "Enables voxel destructions.")]
        [Category("Environment")]
        public bool EnableVoxelDestruction { get => _EnableVoxelDestruction; set => SetValue(ref _EnableVoxelDestruction, value); }
        private bool _EnableVoxelDestruction = true;

        [ProtoMember(125), System.ComponentModel.DefaultValue(5)]
        [Display(Name = "")]
        [Range(0, int.MaxValue)]
        public int MaxDrones { get => _MaxDrones; set => SetValue(ref _MaxDrones, value); }
        private int _MaxDrones = 5;

        [ProtoMember(127), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Drones", Description = "Enables spawning of drones in the world.")]
        [Category("NPCs")]
        public bool EnableDrones { get => _EnableDrones; set => SetValue(ref _EnableDrones, value); }
        private bool _EnableDrones = true;

        [ProtoMember(129), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Wolves", Description = "Enables spawning of wolves in the world.")]
        [Category("NPCs")]
        public bool EnableWolfs { get => _EnableWolfs; set => SetValue(ref _EnableWolfs, value); }
        private bool _EnableWolfs = true;

        [ProtoMember(131), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Spiders", Description = "Enables spawning of spiders in the world.")]
        [Category("NPCs")]
        public bool EnableSpiders { get => _EnableSpiders; set => SetValue(ref _EnableSpiders, value); }
        private bool _EnableSpiders = true;

        [ProtoMember(133), System.ComponentModel.DefaultValue(1f)]
        [Display(Name = "Flora Density Multiplier", Description = "")]
        [Category("Environment")]
        [Range(0, 100)]
        public float FloraDensityMultiplier { get => _FloraDensityMultiplier; set => SetValue(ref _FloraDensityMultiplier, value); }
        private float _FloraDensityMultiplier = 1f;

        [ProtoMember(139, IsRequired = true)]
        [Display(Name = "Block Type World Limits")]
        [Category("Block Limits")]
        public SerializableDictionary<string, short> BlockTypeLimits 
        {
            get => _BlockTypeLimits; 
            set 
            {
                _BlockTypeLimits = value;
                value.ParentModel = this;
                OnPropertyChanged();
            }
        }
        private SerializableDictionary<string, short> _BlockTypeLimits = new SerializableDictionary<string, short>(new Dictionary<string, short>
        {
            { "Assembler", 24 },
            { "Refinery", 24 },
            { "Blast Furnace", 24 },
            { "Antenna", 30 },
            { "Drill", 30 },
            { "InteriorTurret", 50 },
            { "GatlingTurret", 50 },
            { "MissileTurret", 50 },
            { "ExtendedPistonBase", 50 },
            { "MotorStator", 50 },
            { "MotorAdvancedStator", 50 },
            { "ShipWelder", 100 },
            { "ShipGrinder", 150 }
        });

    [ProtoMember(141), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Scripter Role", Description = "Adds a Scripter role, only Scripters and higher ranks will be able to paste and modify scripts.")]
        [Category("Others")]
        public bool EnableScripterRole { get => _EnableScripterRole; set => SetValue(ref _EnableScripterRole, value); }
        private bool _EnableScripterRole = true;

        [ProtoMember(143), System.ComponentModel.DefaultValue(5)]
        [Display(Name = "Min Drop Container Respawn Time", Description = "Defines minimum respawn time for drop containers.")]
        [Category("Others")]
        [Range(0, 100)]
        public int MinDropContainerRespawnTime { get => _MinDropContainerRespawnTime; set => SetValue(ref _MinDropContainerRespawnTime, value); }
        private int _MinDropContainerRespawnTime = 5;

        [ProtoMember(145), System.ComponentModel.DefaultValue(20)]
        [Display(Name = "Max Drop Container Respawn Time", Description = "Defines maximum respawn time for drop containers.")]
        [Category("Others")]
        [Range(0, 100)]
        public int MaxDropContainerRespawnTime { get => _MaxDropContainerRespawnTime; set => SetValue(ref _MaxDropContainerRespawnTime, value); }
        private int _MaxDropContainerRespawnTime = 20;

        [ProtoMember(147), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable friendly missile damage", Description = "Enable explosion damage from missiles being applied to its own grid.")]
        [Category("Environment")]
        public bool EnableTurretsFriendlyFire { get => _EnableTurretsFriendlyFire; set => SetValue(ref _EnableTurretsFriendlyFire, value); }
        private bool _EnableTurretsFriendlyFire = false;

        [ProtoMember(149), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Sub-Grid Damage", Description = "Enables sub-grid damage.")]
        [Category("Environment")]
        public bool EnableSubgridDamage { get => _EnableSubgridDamage; set => SetValue(ref _EnableSubgridDamage, value); }
        private bool _EnableSubgridDamage = false;

        [ProtoMember(151), System.ComponentModel.DefaultValue(3000)]
        [Display(Name = "Sync Distance", Description = "Defines synchronization distance in multiplayer. High distance can slow down server drastically. Use with caution.")]
        [Category("Environment")]
        [Range(1000, 20000)]
        public int SyncDistance { get => _SyncDistance; set => SetValue(ref _SyncDistance, value); }
        private int _SyncDistance = 3000;

        [ProtoMember(153, IsRequired = false)]
        [Display(Name = "Experimental Mode", Description = "Enables experimental mode.")]
        [Category("Others")]
        public bool ExperimentalMode { get => _ExperimentalMode; set => SetValue(ref _ExperimentalMode, value); }
        private bool _ExperimentalMode = true;

        [ProtoMember(155), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Adaptive Simulation Quality", Description = "Enables adaptive simulation quality system. This system is useful if you have a lot of voxel deformations in the world and low simulation speed.")]
        [Category("Others")]
        public bool AdaptiveSimulationQuality { get => _AdaptiveSimulationQuality; set => SetValue(ref _AdaptiveSimulationQuality, value); }
        private bool _AdaptiveSimulationQuality = true;

        [ProtoMember(157), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable voxel hand", Description = "Enables voxel hand.")]
        [Category("Others")]
        public bool EnableVoxelHand { get => _EnableVoxelHand; set => SetValue(ref _EnableVoxelHand, value); }
        private bool _EnableVoxelHand = false;

        private int _RemoveOldIdentitiesH { get; set; } = 0;


        [ProtoMember(159), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Trash Removal Enabled", Description = "Enables trash removal system.")]
        [Category("Trash Removal")]
        public bool TrashRemovalEnabled { get => _TrashRemovalEnabled; set => SetValue(ref _TrashRemovalEnabled, value); }
        private bool _TrashRemovalEnabled = true;

        [ProtoMember(160), System.ComponentModel.DefaultValue(15)]
        [Display(Name = "Stop Grids Period (m)", Description = "Defines time in minutes after which grids will be stopped if far from player. Set 0 to disable.")]
        [Category("Trash Removal")]
        [Range(0, int.MaxValue)]
        public int StopGridsPeriodMin { get => _StopGridsPeriodMin; set => SetValue(ref _StopGridsPeriodMin, value); }
        private int _StopGridsPeriodMin = 15;

        [ProtoMember(161), System.ComponentModel.DefaultValue(7706)]
        [Display(Name = "Trash Removal Flags", Description = "Defines flags for trash removal system.")]
        [Category("Trash Removal")]
        public int TrashFlagsValue { get => _TrashFlagsValue; set => SetValue(ref _TrashFlagsValue, value); }
        private int _TrashFlagsValue = 7706;

        [ProtoMember(162), System.ComponentModel.DefaultValue(0)]
        [Display(Name = "AFK Timeout", Description = "Defines time in minutes after which inactive players will be kicked. 0 is off.")]
        [Category("Trash Removal")]
        [Range(0, int.MaxValue)]
        public int AFKTimeountMin { get => _AFKTimeountMin; set => SetValue(ref _AFKTimeountMin, value); }
        private int _AFKTimeountMin = 0;

        [ProtoMember(163), System.ComponentModel.DefaultValue(20)]
        [Display(Name = "Block Count Threshold", Description = "Defines block count threshold for trash removal system.")]
        [Category("Trash Removal")]
        [Range(0, int.MaxValue)]
        public int BlockCountThreshold { get => _BlockCountThreshold; set => SetValue(ref _BlockCountThreshold, value); }
        private int _BlockCountThreshold = 20;

        [ProtoMember(165), System.ComponentModel.DefaultValue(500f)]
        [Display(Name = "Player Distance Threshold [m]", Description = "Defines player distance threshold for trash removal system.")]
        [Category("Trash Removal")]
        public float PlayerDistanceThreshold { get => _PlayerDistanceThreshold; set => SetValue(ref _PlayerDistanceThreshold, value); }
        private float _PlayerDistanceThreshold = 500f;

        private float PlayerInactivityThreshold { get; set; } = 0;

        [ProtoMember(171), System.ComponentModel.DefaultValue(15)]
        [Display(Name = "Character Removal Threshold [mins]", Description = "Defines character removal threshold for trash removal system. If player disconnects it will remove his character after this time.\n Set to 0 to disable.")]
        [Category("Trash Removal")]
        [Range(0, int.MaxValue)]
        public int PlayerCharacterRemovalThreshold { get => _PlayerCharacterRemovalThreshold; set => SetValue(ref _PlayerCharacterRemovalThreshold, value); }
        private int _PlayerCharacterRemovalThreshold = 15;

        [ProtoMember(173), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Voxel Reverting Enabled", Description = "Enables system for voxel reverting.")]
        [Category("Trash Removal")]
        public bool VoxelTrashRemovalEnabled { get => _VoxelTrashRemovalEnabled; set => SetValue(ref _VoxelTrashRemovalEnabled, value); }
        private bool _VoxelTrashRemovalEnabled = false;

        [ProtoMember(175), System.ComponentModel.DefaultValue(5000f)]
        [Display(Name = "Distance voxel from player (m)", Description = "Only voxel chunks that are further from player will be reverted.")]
        [Category("Trash Removal")]
        public float VoxelPlayerDistanceThreshold { get => _VoxelPlayerDistanceThreshold; set => SetValue(ref _VoxelPlayerDistanceThreshold, value); }
        private float _VoxelPlayerDistanceThreshold = 5000f;

        [ProtoMember(177), System.ComponentModel.DefaultValue(5000f)]
        [Display(Name = "Distance voxel from grid (m)", Description = "Only voxel chunks that are further from any grid will be reverted.")]
        [Category("Trash Removal")]
        public float VoxelGridDistanceThreshold { get => _VoxelGridDistanceThreshold; set => SetValue(ref _VoxelGridDistanceThreshold, value); }
        private float _VoxelGridDistanceThreshold = 5000f;

        [ProtoMember(179), System.ComponentModel.DefaultValue(24)]
        [Display(Name = "Voxel age (min)", Description = "Only voxel chunks that have been modified longer time age may be reverted.")]
        [Category("Trash Removal")]
        [Range(0, int.MaxValue)]
        public int VoxelAgeThreshold { get => _VoxelAgeThreshold; set => SetValue(ref _VoxelAgeThreshold, value); }
        private int _VoxelAgeThreshold = 24;

        [ProtoMember(181), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Progression", Description = "Enables research progression.")]
        [Category("Others")]
        public bool EnableResearch { get => _EnableResearch; set => SetValue(ref _EnableResearch, value); }
        private bool _EnableResearch = false;

        [ProtoMember(183), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Good.bot Hints", Description = "Enables Good.bot hints in the world. If user has disabled hints, this will not override that.")]
        [Category("Others")]
        public bool EnableGoodBotHints { get => _EnableGoodBotHints; set => SetValue(ref _EnableGoodBotHints, value); }
        private bool _EnableGoodBotHints = false;

        [ProtoMember(185), System.ComponentModel.DefaultValue(16000f)]
        [Display(Name = "Optimal respawn distance", Description = "Sets optimal distance in meters the game should take into consideration when spawning new player near others.")]
        [Category("Players")]
        public float OptimalSpawnDistance { get => _OptimalSpawnDistance; set => SetValue(ref _OptimalSpawnDistance, value); }
        private float _OptimalSpawnDistance = 16000f;

        [ProtoMember(187), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Autorespawn", Description = "Enables automatic respawn at nearest available respawn point")]
        [Category("Players")]
        public bool EnableAutorespawn { get => _EnableAutorespawn; set => SetValue(ref _EnableAutorespawn, value); }
        private bool _EnableAutorespawn = true;

        [ProtoMember(188), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Bounty Contracts", Description = "If enabled bounty contracts will be available on stations.")]
        [Category("Players")]
        public bool EnableBountyContracts { get => _EnableBountyContracts; set => SetValue(ref _EnableBountyContracts, value); }
        private bool _EnableBountyContracts = true;


        [ProtoMember(189), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Enable Supergridding", Description = "Allows super gridding exploit to be used.")]
        [Category("Others")]
        public bool EnableSupergridding { get => _EnableSupergridding; set => SetValue(ref _EnableSupergridding, value); }
        private bool _EnableSupergridding;


        [ProtoMember(191)]
        [Display(Name = "Enable Economy", Description = "Enables economy features.")]
        [Category("NPCs")]
        public bool EnableEconomy { get => _EnableEconomy; set => SetValue(ref _EnableEconomy, value); }
        private bool _EnableEconomy;

        [ProtoMember(194), System.ComponentModel.DefaultValue(2f)]
        [Display(Name = "Deposits Count Coefficient", Description = "Resource deposits count coefficient for generated world content (voxel generator version > 2).")]
        [Category("Environment")]
        [Range(0, 10)]
        public float DepositsCountCoefficient { get => _DepositsCountCoefficient; set => SetValue(ref _DepositsCountCoefficient, value); }
        private float _DepositsCountCoefficient = 2f;

        [ProtoMember(197), System.ComponentModel.DefaultValue(30f)]
        [Display(Name = "Deposit Size Denominator", Description = "Resource deposit size denominator for generated world content (voxel generator version > 2).")]
        [Category("Environment")]
        [Range(1.0, 100.0)]
        public float DepositSizeDenominator { get => _DepositSizeDenominator; set => SetValue(ref _DepositSizeDenominator, value); }
        private float _DepositSizeDenominator = 30f;

        [ProtoMember(198), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable weather system", Description = "Enable automatic weather generation on planets.")]
        [Category("Environment")]
        public bool WeatherSystem { get => _WeatherSystem; set => SetValue(ref _WeatherSystem, value); }
        private bool _WeatherSystem = true;


        [ProtoMember(199)]
        [Display(Name = "Enable Lightning Damage", Description = "Lightning strikes from weather can damage grids.")]
        [Category("Environment")]
        public bool WeatherLightingDamage { get => _WeatherLightingDamage; set => SetValue(ref _WeatherLightingDamage, value); }
        private bool _WeatherLightingDamage = true;


        [ProtoMember(200), System.ComponentModel.DefaultValue(1f)]
        [Display(Name = "Harvest Ratio Multiplier", Description = "Harvest ratio multiplier for drills.")]
        [Category("Multipliers")]
        [Range(0.0, 100.0)]
        public float HarvestRatioMultiplier { get => _HarvestRatioMultiplier; set => SetValue(ref _HarvestRatioMultiplier, value); }
        private float _HarvestRatioMultiplier = 1f;

        [ProtoMember(203), System.ComponentModel.DefaultValue(15)]
        [Display(Name = "NPC Factions Count", Description = "The number of NPC factions generated on the start of the world.")]
        [Category("NPCs")]
        [Range(8.0, 100.0)]
        public int TradeFactionsCount { get => _TradeFactionsCount; set => SetValue(ref _TradeFactionsCount, value); }
        private int _TradeFactionsCount = 15;

        [ProtoMember(206), System.ComponentModel.DefaultValue(10000000.0)]
        [Display(Name = "Stations Inner Radius", Description = "The inner radius [m] (center is in 0,0,0), where stations can spawn. Does not affect planet-bound stations (surface Outposts and Orbital stations).")]
        [Category("NPCs")]
        [Range(200000.0, 9.2233720368547758E+18)]
        public double StationsDistanceInnerRadius { get => _StationsDistanceInnerRadius; set => SetValue(ref _StationsDistanceInnerRadius, value); }
        private double _StationsDistanceInnerRadius = 10000000.0;

        [ProtoMember(209), System.ComponentModel.DefaultValue(10000000.0)]
        [Display(Name = "Stations Outer Radius Start", Description = "The outer radius [m] (center is in 0,0,0), where stations can spawn. Does not affect planet-bound stations (surface Outposts and Orbital stations).")]
        [Category("NPCs")]
        [Range(500000.0, 9.2233720368547758E+18)]
        public double StationsDistanceOuterRadiusStart { get => _StationsDistanceOuterRadiusStart; set => SetValue(ref _StationsDistanceOuterRadiusStart, value); }
        private double _StationsDistanceOuterRadiusStart = 10000000.0;

        [ProtoMember(212), System.ComponentModel.DefaultValue(30000000.0)]
        [Display(Name = "Stations Outer Radius End", Description = "The outer radius [m] (center is in 0,0,0), where stations can spawn. Does not affect planet-bound stations (surface Outposts and Orbital stations).")]
        [Category("NPCs")]
        [Range(1000000.0, 9.2233720368547758E+18)]
        public double StationsDistanceOuterRadiusEnd { get => _StationsDistanceOuterRadiusEnd; set => SetValue(ref _StationsDistanceOuterRadiusEnd, value); }
        private double _StationsDistanceOuterRadiusEnd = 30000000.0;

        [ProtoMember(215), System.ComponentModel.DefaultValue(1200)]
        [Display(Name = "Economy tick time", Description = "Time period between two economy updates.")]
        [Category("NPCs")]
        [Range(300, 3600)]
        public int EconomyTickInSeconds { get => _EconomyTickInSeconds; set => SetValue(ref _EconomyTickInSeconds, value); }
        private int _EconomyTickInSeconds = 1200;

        [ProtoMember(219, IsRequired = true)]
        private List<string> SuppressedWarnings = new List<string>();


        [ProtoMember(220), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable family sharing", Description = "Enables shared accounts to join multiplayer games.")]
        [Category("Players")]
        public bool FamilySharing { get => _FamilySharing; set => SetValue(ref _FamilySharing, value); }
        private bool _FamilySharing = true;

        [ProtoMember(222), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable PCU trading", Description = "Enable trading of PCUs between players or factions depending on PCU settings.")]
        [Category("Players")]
        public bool EnablePcuTrading { get => _EnablePcuTrading; set => SetValue(ref _EnablePcuTrading, value); }
        private bool _EnablePcuTrading = true;

        [ProtoMember(224)]
        [Display(Name = "Enable Selective Physics Updates", Description = "When enabled game will update physics only in the specific clusters, which are necessary. Dedicated server options only.")]
        [Category("Others")]
        public bool EnableSelectivePhysicsUpdates { get => enableSelectivePhysicsUpdates; set => SetValue(ref enableSelectivePhysicsUpdates, value); }
        private bool enableSelectivePhysicsUpdates;

        [ProtoMember(228), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable predefined asteroids", Description = "To conserve memory, predefined asteroids has to be disabled on consoles.")]
        [Category("Others")]
        public bool PredefinedAsteroids { get => _PredefinedAsteroids; set => SetValue(ref _PredefinedAsteroids, value); }
        private bool _PredefinedAsteroids = true;

        [ProtoMember(236), System.ComponentModel.DefaultValue(99)]
        [Display(Name = "Max Planet Types", Description = "Limit maximum number of types of planets in the world.")]
        [Category("Others")]
        [Range(0, 99)]
        public int MaxPlanets { get => _MaxPlanets; set => SetValue(ref _MaxPlanets, value); }
        private int _MaxPlanets = 99;

        [ProtoMember(240), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Offensive Words Filtering", Description = "Filter offensive words from all input methods.")]
        [Category("Others")]
        public bool OffensiveWordsFiltering { get => _OffensiveWordsFiltering; set => SetValue(ref _OffensiveWordsFiltering, value); }
        private bool _OffensiveWordsFiltering = false;

        [ProtoMember(245), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Adjustable Max Vehicle Speed")]
        [Category("Environment")]
        public bool AdjustableMaxVehicleSpeed { get => _AdjustableMaxVehicleSpeed; set => SetValue(ref _AdjustableMaxVehicleSpeed, value); }
        private bool _AdjustableMaxVehicleSpeed = true;

        [ProtoMember(250), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Friendly Fire")]
        [Category("PvP")]
        public bool EnableFriendlyFire { get => _EnableFriendlyFire; set => SetValue(ref _EnableFriendlyFire, value); }
        private bool _EnableFriendlyFire = true;

        [ProtoMember(252), System.ComponentModel.DefaultValue(1f)]
        [Display(Name = "Character Speed Multiplier")]
        [Category("Players")]
        [Range(0.75, 1.0)]
        public float CharacterSpeedMultiplier { get => _CharacterSpeedMultiplier; set => SetValue(ref _CharacterSpeedMultiplier, value); }
        private float _CharacterSpeedMultiplier = 1f;

        [ProtoMember(253), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable weapon recoil.")]
        [Category("Players")]
        public bool EnableRecoil { get => _EnableRecoil; set => SetValue(ref _EnableRecoil, value); }
        private bool _EnableRecoil = true;

        [ProtoMember(254), System.ComponentModel.DefaultValue(1f)]
        [Display(Name = "Environment Damage Multiplier", Description = "This multiplier only applies for damage caused to the player by environment.")]
        [Category("Players")]
        [Range(0, 2)]
        public float EnvironmentDamageMultiplier { get => _EnvironmentDamageMultiplier; set => SetValue(ref _EnvironmentDamageMultiplier, value); }
        private float _EnvironmentDamageMultiplier = 1f;

        [ProtoMember(256), System.ComponentModel.DefaultValue(5f)]
        [Display(Name = "Backpack Despawn Time", Description = "Sets the timer (minutes) for the backpack to be removed from the world. Default is 5 minutes.")]
        [Category("Players")]
        [Range(0, 10)]
        public float BackpackDespawnTimer { get => _BackpackDespawnTimer; set => SetValue(ref _BackpackDespawnTimer, value); }
        private float _BackpackDespawnTimer = 5f;

        [ProtoMember(257), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Show Faction Player Names", Description = "Shows player names above the head if they are in the same faction and personal broadcast is off.")]
        [Category("Players")]
        public bool EnableFactionPlayerNames { get => _EnableFactionPlayerNames; set => SetValue(ref _EnableFactionPlayerNames, value); }
        private bool _EnableFactionPlayerNames = true;

        [ProtoMember(258), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Team Score Counters", Description = "Show team scores at the top of the screen")]
        [Category("Others")]
        public bool EnableTeamScoreCounters { get => _EnableTeamScoreCounters; set => SetValue(ref _EnableTeamScoreCounters, value); }
        private bool _EnableTeamScoreCounters = true;

        [ProtoMember(259), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Space Suit Respawn", Description = "Enables player to respawn in space suit")]
        [Category("Players")]
        public bool EnableSpaceSuitRespawn { get => _EnableSpaceSuitRespawn; set => SetValue(ref _EnableSpaceSuitRespawn, value); }
        private bool _EnableSpaceSuitRespawn = true;

        [ProtoMember(261)]
        [Display(Name = "Enable Faction Voice Chat", Description = "Faction Voice Chat removes the need of antennas and broadcasting of the character for faction.")]
        [Category("PvP")]
        public bool EnableFactionVoiceChat { get => _EnableFactionVoiceChat; set => SetValue(ref _EnableFactionVoiceChat, value); }
        private bool _EnableFactionVoiceChat = true;


        [ProtoMember(262), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable ORCA", Description = "Enable advanced Optimal Reciprocal Collision Avoidance")]
        [Category("NPCs")]
        public bool EnableOrca { get => _EnableOrca; set => SetValue(ref _EnableOrca, value); }
        private bool _EnableOrca = true;

        [ProtoMember(264), System.ComponentModel.DefaultValue(50)]
        [Display(Name = "Max Production Queue Length ", Description = "Maximum allowed length of a production queue. Can affect performance.")]
        [Category("Others")]
        [Range(0, 99999)]
        public int MaxProductionQueueLength { get => _MaxProductionQueueLength; set => SetValue(ref _MaxProductionQueueLength, value); }
        private int _MaxProductionQueueLength = 50;

        [ProtoMember(266), System.ComponentModel.DefaultValue(15000L)]
        [Display(Name = "Prefetch Voxels Range Limit", Description = "Defines at what maximum distance weapons could interact with voxels.")]
        [Category("Environment")]
        [Range(0, 100000)]
        public long PrefetchShapeRayLengthLimit { get => _PrefetchShapeRayLengthLimit; set => SetValue(ref _PrefetchShapeRayLengthLimit, value); }
        private long _PrefetchShapeRayLengthLimit = 15000L;

        [ProtoMember(268), System.ComponentModel.DefaultValue(20f)]
        [Display(Name = "Enemy Target Indicator Distance [m]", Description = "Defines the maximum distance to show the enemy target indicator.")]
        [Category("PvP")]
        [Range(0, 1000)]
        public float EnemyTargetIndicatorDistance { get => _EnemyTargetIndicatorDistance; set => SetValue(ref _EnemyTargetIndicatorDistance, value); }
        private float _EnemyTargetIndicatorDistance = 20f;


        [ProtoMember(270), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Platform Trash Setting Override", Description = "Enable trash settings to be overriden by console specific settings")]
        [Category("Trash Removal")]
        public bool EnableTrashSettingsPlatformOverride { get => _EnableTrashSettingsPlatformOverride; set => SetValue(ref _EnableTrashSettingsPlatformOverride, value); }
        private bool _EnableTrashSettingsPlatformOverride = true;


        [ProtoMember(271), System.ComponentModel.DefaultValue(0)]
        [Display(Name = "Minimum world size [km]", Description = "World size can't be selected lower than this value")]
        [Category("Environment")]
        public int MinimumWorldSize { get => _MinimumWorldSize; set => SetValue(ref _MinimumWorldSize, value); }
        private int _MinimumWorldSize;

        [ProtoMember(272), System.ComponentModel.DefaultValue(100)]
        [Display(Name = "Max Cargo Bags", Description = "The maximum number of existing cargo bags.")]
        [Range(2, 1024)]
        [Category("Environment")]
        public short MaxCargoBags { get => _MaxCargoBags; set => SetValue(ref _MaxCargoBags, value); }
        private short _MaxCargoBags = 100;

        [ProtoMember(273), System.ComponentModel.DefaultValue(30)]
        [Display(Name = "Max Cargo Bags Lifetime", Description = "The maximum amount of time (in minutes) allowed for cargo bags to be alive before deletion.")]
        [Range(2, 1024)]
        [Category("Environment")]
        public short TrashCleanerCargoBagsMaxLiveTime { get => _TrashCleanerCargoBagsMaxLiveTime; set => SetValue(ref _TrashCleanerCargoBagsMaxLiveTime, value); }
        private short _TrashCleanerCargoBagsMaxLiveTime = 30;

        [ProtoMember(274), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Scrap Drops", Description = "Allow scrap to be dropped from destroyed blocks")]
        [Category("Environment")]
        public bool ScrapEnabled { get => _ScrapEnabled; set => SetValue(ref _ScrapEnabled, value); }
        private bool _ScrapEnabled = true;

        [ProtoMember(275), System.ComponentModel.DefaultValue(200)]
        [Display(Name = "Max Broadcast Controller distance when owner offline [m]", Description = "The maximum distance Broadcast Controller will transmit messages when its owner is offline.")]
        [Range(0, 20000)]
        [Category("Environment")]
        public int BroadcastControllerMaxOfflineTransmitDistance { get => _BroadcastControllerMaxOfflineTransmitDistance; set => SetValue(ref _BroadcastControllerMaxOfflineTransmitDistance, value); }
        private int _BroadcastControllerMaxOfflineTransmitDistance = 200;

        [ProtoMember(276), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Temporary Containers", Description = "Enable Temporary Containers to spawn after destroying block with inventory.")]
        [Category("Environment")]
        public bool TemporaryContainers { get => _TemporaryContainers; set => SetValue(ref _TemporaryContainers, value); }
        private bool _TemporaryContainers = true;

        [ProtoMember(278), System.ComponentModel.DefaultValue(15)]
        [Display(Name = "Global Encounter Timer [min]", Description = "Global Encounter spawns every X minutes.")]
        [Range(1, 1440)]
        [Category("NPCs")]
        public int GlobalEncounterTimer { get => globalEncounterTimer; set => SetValue(ref globalEncounterTimer , value); }
        private int globalEncounterTimer = 15;

        [ProtoMember(280), System.ComponentModel.DefaultValue(1)]
        [Display(Name = "Global Encounter Cap", Description = "Maximum of active Global Encounters at the same time. Turned off when 0.")]
        [Range(0, 5)]
        [Category("NPCs")]
        public int GlobalEncounterCap { get => globalEncounterCap; set => SetValue(ref globalEncounterCap , value); }
        private int globalEncounterCap = 1;

        [ProtoMember(282), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Global Encounter Enable Removal", Description = "Enable of removal of Global Encounters.")]
        [Category("NPCs")]
        public bool GlobalEncounterEnableRemovalTimer { get => globalEncounterEnableRemovalTimer; set => SetValue(ref globalEncounterEnableRemovalTimer , value); }
        private bool globalEncounterEnableRemovalTimer = true;

        [ProtoMember(284), System.ComponentModel.DefaultValue(90)]
        [Display(Name = "Removal Timer Min [mins]", Description = "Minimum removal timer [minutes] for Global Encounters.")]
        [Range(90, 180)]
        [Category("NPCs")]
        public int GlobalEncounterMinRemovalTimer { get => globalEncounterMinRemovalTimer; set => SetValue(ref globalEncounterMinRemovalTimer , value); }
        private int globalEncounterMinRemovalTimer = 90;

        [ProtoMember(286), System.ComponentModel.DefaultValue(180)]
        [Display(Name = "Removal Timer Max [mins]", Description = "Maximum removal timer [minutes] for Global Encounters.")]
        [Range(91, 180)]
        [Category("NPCs")]
        public int GlobalEncounterMaxRemovalTimer { get => globalEncounterMaxRemovalTimer; set => SetValue(ref globalEncounterMaxRemovalTimer , value); }
        private int globalEncounterMaxRemovalTimer = 180;

        [ProtoMember(288), System.ComponentModel.DefaultValue(30)]
        [Display(Name = "Removal Time Clock [mins]", Description = "When the game should start countdown for removal of Global Encounter.")]
        [Range(15, 60)]
        [Category("NPCs")]
        public int GlobalEncounterRemovalTimeClock { get => globalEncounterRemovalTimeClock; set => SetValue(ref globalEncounterRemovalTimeClock , value); }
        private int globalEncounterRemovalTimeClock = 30;

        [ProtoMember(290), System.ComponentModel.DefaultValue((float)0.35f)]
        [Display(Name = "Encounter Density", Description = "Defines density of the procedurally generated encounters.")]
        [Category("Environment")]
        [Range(0, 1)]
        public float EncounterDensity { get => encounterDensity; set => SetValue(ref encounterDensity , value); }
        private float encounterDensity = 0.35f;

        [ProtoMember(292), System.ComponentModel.DefaultValue(6)]
        public int EncounterGeneratorVersion { get => encounterGeneratorVersion; set => SetValue(ref encounterGeneratorVersion , value); }
        private int encounterGeneratorVersion = 6;

        [ProtoMember(357)]
        [Display(Name = "Reputation Decay", Description = "Reputation will decay back to default values over time.")]
        [Category("NPCs")]
        public float ReputationDecayRate { get => _ReputationDecayRate; set => SetValue(ref _ReputationDecayRate, value); }
        private float _ReputationDecayRate;

        [ProtoMember(296), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Planetary Encounters", Description = "Enables planetary encounters in the world.")]
        [Category("NPCs")]
        public bool EnablePlanetaryEncounters { get => enablePlanetaryEncounters; set => SetValue(ref enablePlanetaryEncounters , value); }
        private bool enablePlanetaryEncounters = true;

        [ProtoMember(298), System.ComponentModel.DefaultValue((float)15f)]
        [Display(Name = "Installations Timer Min [mins]", Description = "Minimum [minutes] for Planetary Encounter spawn timer.")]
        [Range(1, 240)]
        [Category("NPCs")]
        public float PlanetaryEncounterTimerMin { get => planetaryEncounterTimerMin; set => SetValue(ref planetaryEncounterTimerMin , value); }
        private float planetaryEncounterTimerMin = 15f;

        [ProtoMember(300), System.ComponentModel.DefaultValue((float)30f)]
        [Display(Name = "Installations Timer Max [mins]", Description = "Maximum [minutes] for Planetary Encounter spawn timer.")]
        [Range(1, 240)]
        [Category("NPCs")]
        public float PlanetaryEncounterTimerMax { get => planetaryEncounterTimerMax; set => SetValue(ref planetaryEncounterTimerMax , value); }
        private float planetaryEncounterTimerMax = 30f;

        [ProtoMember(302), System.ComponentModel.DefaultValue(7000)]
        [Display(Name = "Existing structures allowed [m]", Description = "Minimum distance to existing structures for Planetary Encounter spawns.")]
        [Range(1000, 10000)]
        [Category("NPCs")]
        public int PlanetaryEncounterExistingStructuresRange { get => planetaryEncounterExistingStructuresRange; set => SetValue(ref planetaryEncounterExistingStructuresRange , value); }
        private int planetaryEncounterExistingStructuresRange = 7000;

        [ProtoMember(304), System.ComponentModel.DefaultValue(10000)]
        [Display(Name = "Existing installations allowed [m]", Description = "Claim area radius for Planetary Encounter spawns - no more installations would spawn there until clean-up.")]
        [Range(1000, 120000)]
        [Category("NPCs")]
        public int PlanetaryEncounterAreaLockdownRange { get => planetaryEncounterAreaLockdownRange; set => SetValue(ref planetaryEncounterAreaLockdownRange , value); }
        private int planetaryEncounterAreaLockdownRange = 10000;

        [ProtoMember(306), System.ComponentModel.DefaultValue(6000)]
        [Display(Name = "Desired spawn distance [m]", Description = "Player-based distance for Planetary Encounter spawns.")]
        [Range(1000, 15000)]
        [Category("NPCs")]
        public int PlanetaryEncounterDesiredSpawnRange { get => planetaryEncounterDesiredSpawnRange; set => SetValue(ref planetaryEncounterDesiredSpawnRange , value); }
        private int planetaryEncounterDesiredSpawnRange = 6000;

        [ProtoMember(308), System.ComponentModel.DefaultValue(20000)]
        [Display(Name = "Presence distance [m]", Description = "Player presence within this range prevents installation auto-removal.")]
        [Range(3000, 120000)]
        [Category("NPCs")]
        public int PlanetaryEncounterPresenceRange { get => planetaryEncounterPresenceRange; set => SetValue(ref planetaryEncounterPresenceRange , value); }
        private int planetaryEncounterPresenceRange = 20000;

        [ProtoMember(310), System.ComponentModel.DefaultValue((float)120f)]
        [Display(Name = "Installations despawn timeout [mins]", Description = "Timeout [minutes] for permanent installation auto-removal.")]
        [Range(5, 1440)]
        [Category("NPCs")]
        public float PlanetaryEncounterDespawnTimeout { get => planetaryEncounterDespawnTimeout; set => SetValue(ref planetaryEncounterDespawnTimeout , value); }
        private float planetaryEncounterDespawnTimeout = 120f;

        [ProtoMember(316)]
        [Display(Name = "Limit Blocks by")]
        [Category("Block Limits")]
        public LimitBlocksByOption LimitBlocksBy { get => limitBlocksBy; set => SetValue(ref limitBlocksBy , value); }
        private LimitBlocksByOption limitBlocksBy;

        [ProtoMember(320), System.ComponentModel.DefaultValue(100)]
        [Display(Name = "Max messages in HUD chat", Description = "Maximum number of messages displayed in HUD chat")]
        [Category("Others")]
        public int MaxHudChatMessageCount { get => maxHudChatMessageCount; set => SetValue(ref maxHudChatMessageCount , value); }
        private int maxHudChatMessageCount = 100;


        [ProtoMember(325)]
        [Display(Name = "Enable Share Inertia Tensor", Description = "Enables experimental feature to share inertia tensor.")]
        [Category("Others")]
        public bool EnableShareInertiaTensor { get => enableShareInertiaTensor; set => SetValue(ref enableShareInertiaTensor, value); }
        private bool enableShareInertiaTensor;

        [ProtoMember(330)]
        [Display(Name = "Enable Unsafe Piston Impulses", Description = "Enables unsafe impulses (experimental feature) for Piston block.")]
        [Category("Others")]
        public bool EnableUnsafePistonImpulses { get => enableUnsafePistonImpulses; set => SetValue(ref enableUnsafePistonImpulses, value); }
        private bool enableUnsafePistonImpulses;

        [ProtoMember(335)]
        [Display(Name = "Enable Unsafe Rotor Torques", Description = "Enables unsafe torques (experimental feature) for Rotor blocks.")]
        [Category("Others")]
        public bool EnableUnsafeRotorTorques { get => enableUnsafeRotorTorques; set => SetValue(ref enableUnsafeRotorTorques, value); }
        private bool enableUnsafeRotorTorques;


        [ProtoMember(340), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Radiation", Description = "Enable radiation hazards. Requires Airtightness.")]
        [Category("Environment")]
        public bool EnableRadiation { get => enableRadiation; set => SetValue(ref enableRadiation, value); }
        private bool enableRadiation = true;


        [ProtoMember(345), System.ComponentModel.DefaultValue(1f)]
        [Display(Name = "Solar Radiation Intensity", Description = "A multiplier for the amount of radiation gained in space from sun exposure. Requires Airtightness and Radiation.")]
        [Range(0, 100)]
        [Category("Environment")]
        public float SolarRadiationIntensity { get => _SolarRadiationIntensity; set => SetValue(ref _SolarRadiationIntensity, value); }
        private float _SolarRadiationIntensity = 1f;


        [ProtoMember(350, IsRequired = false), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Reset forageable items", Description = "Enables reseting forageable items.")]
        [Category("Trash Removal")]
        public bool ResetForageableItems { get => _ResetForageableItems; set => SetValue(ref _ResetForageableItems, value); }
        private bool _ResetForageableItems = true;


        [ProtoMember(351, IsRequired = false), System.ComponentModel.DefaultValue(30)]
        [Display(Name = "Reset forageable items time (min)", Description = "Defines time in minutes after which forageable items are reset.")]
        [Range(1, 999999)]
        [Category("Trash Removal")]
        public int ResetForageableItemsTimeM { get => _ResetForageableItemsTimeM; set => SetValue(ref _ResetForageableItemsTimeM, value); }
        private int _ResetForageableItemsTimeM = 30;


        [ProtoMember(352, IsRequired = false), System.ComponentModel.DefaultValue(3000)]
        [Display(Name = "Reset forageable items distance (m)", Description = "Defines minimum distance from player for forageable items to reset.")]
        [Range(1, 999999)]
        [Category("Trash Removal")]
        public int ResetForageableItemsDistance { get => _ResetForageableItemsDistance; set => SetValue(ref _ResetForageableItemsDistance, value); }
        private int _ResetForageableItemsDistance = 3000;


        [ProtoMember(353), System.ComponentModel.DefaultValue(1)]
        [Display(Name = "Food Consumption Rate", Description = "This value impacts how quickly the player becomes hungry, as well as how quickly food production occurs.")]
        [Range(0, 1)]
        [Category("Environment")]
        public float FoodConsumptionRate { get => _FoodConsumptionRate; set => SetValue(ref _FoodConsumptionRate, value); }
        private float _FoodConsumptionRate = 1;


        [ProtoMember(354), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Survival Buffs", Description = "Enable buffs and enhancements which player characters earn over time. These benefits are lost if the player respawns.")]
        [Category("Players")]
        public bool EnableSurvivalBuffs { get => _EnableSurvivalBuffs; set => SetValue(ref _EnableSurvivalBuffs, value); }
        private bool _EnableSurvivalBuffs = true;

		[ProtoMember(380), System.ComponentModel.DefaultValue(0.004f)]
        [Display(Name = "Minutes Per Km", Description = "Time (minutes) added to retrieval per kilometer from original storage location (MinimumTime + ((MinutesPerPCU * PCU) + (MinutesPerKm * Distance)) * WorldSettingValue")]
        [Range(0, 1)]
        [Category("Others")]
        public float GridStorageMinutesPerKm { get => _GridStorageMinutesPerKm; set => SetValue(ref _GridStorageMinutesPerKm, value); }
        private float _GridStorageMinutesPerKm = 0.004f;


        [ProtoMember(388), System.ComponentModel.DefaultValue(60)]
        [Display(Name = "Combat Cooldown", Description = "Duration in seconds a grid must be free from combat before it can be stored. Set to 0 to disable.")]
        [Range(0, 3600)]
        [Category("Others")]
        public int GridStorageCombatCooldown { get => _GridStorageCombatCooldown; set => SetValue(ref _GridStorageCombatCooldown, value); }
        private int _GridStorageCombatCooldown = 60;


        [ProtoMember(391)]
        [Display(Name = "Max Retrieve Distance", Description = "Maximum distance in meters a Services Terminal can be from the original storage location to retrieve a grid. Set to 0 to disable.")]
        [Range(0.0, 10000000000.0)]
        [Category("Others")]
        public double GridStorageMaxDistance { get => _GridStorageMaxDistance; set => SetValue(ref _GridStorageMaxDistance, value); }
        private double _GridStorageMaxDistance;


        [ProtoMember(355), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Reduced Stats", Description = "Upon respawning, all players will have their health, oxygen, gas tank levels, and other stats set to critically low levels.")]
        [Category("Players")]
        public bool EnableReducedStatsOnRespawn { get => _EnableReducedStatsOnRespawn; set => SetValue(ref _EnableReducedStatsOnRespawn, value); }
        private bool _EnableReducedStatsOnRespawn = true;


        [ProtoMember(359)]
        [Display(Name = "Max Stored Grids", Description = "The maximum number of grids a player can send to storage using a Services Terminal. Set to 0 to disable grid storage in the world.")]
        [Category("Others")]
        public int GridStorageMaxPerPlayer { get => _GridStorageMaxPerPlayer; set => SetValue(ref _GridStorageMaxPerPlayer, value); }
        private int _GridStorageMaxPerPlayer;

        [ProtoMember(361)]
        [Display(Name = "Grid Storage Queue Limit", Description = "")]
        [Category("Others")]
        public int GridStorageQueueLimit { get => _GridStorageQueueLimit; set => SetValue(ref _GridStorageQueueLimit, value); }
        private int _GridStorageQueueLimit;

        [ProtoMember(363)]
        [Display(Name = "Max Retrieval Time", Description = "Time to retrieve (minutes) would be limited by this value.")]
        [Category("Others")]
        public float GridStorageRetrievalTimeMaxMinutes { get => _GridStorageRetrievalTimeMaxMinutes; set => SetValue(ref _GridStorageRetrievalTimeMaxMinutes, value); }
        private float _GridStorageRetrievalTimeMaxMinutes;

        [ProtoMember(365)]
        [Display(Name = "Min Retrieval Time", Description = "Time to retrieve a grid (minutes) is (MinimumTime + MinutesPerPCU * PCU) * WorldSettingValue")]
        [Category("Others")]
        public float GridStorageRetrievalTimeMinMinutes { get => _GridStorageRetrievalTimeMinMinutes; set => SetValue(ref _GridStorageRetrievalTimeMinMinutes, value); }
        private float _GridStorageRetrievalTimeMinMinutes;

        [ProtoMember(367)]
        [Display(Name = "Grid Storage Retrieval Time", Description = "Adjusts how quickly grids can be retrieved from storage when using a Services Terminal.")]
        [Category("Others")]
        public float GridStorageRetrievalTimeMultiplier { get => _GridStorageRetrievalTimeMultiplier; set => SetValue(ref _GridStorageRetrievalTimeMultiplier, value); }
        private float _GridStorageRetrievalTimeMultiplier;

        [ProtoMember(369)]
        [Display(Name = "Minutes Per PCU", Description = "Time to retrieve a grid (minutes) is (MinimumTime + MinutesPerPCU * PCU) * WorldSettingValue")]
        [Category("Others")]
        public float GridStorageMinutesPerPCU { get => _GridStorageMinutesPerPCU; set => SetValue(ref _GridStorageMinutesPerPCU, value); }
        private float _GridStorageMinutesPerPCU;

        [ProtoMember(371)]
        [Display(Name = "Expedite Factor", Description = "Remaining time to retrieve a grid is multiplied by this value when a player uses 'expedite' feature")]
        [Category("Others")]
        public float GridStorageExpediteFactor { get => _GridStorageExpediteFactor; set => SetValue(ref _GridStorageExpediteFactor, value); }
        private float _GridStorageExpediteFactor;

        [ProtoMember(373)]
        [Display(Name = "Expedite Cost", Description = "Credits cost per remaining second for the 'expedite' feature")]
        [Category("Others")]
        public float GridStorageExpediteCostPerSecond { get => _GridStorageExpediteCostPerSecond; set => SetValue(ref _GridStorageExpediteCostPerSecond, value); }
        private float _GridStorageExpediteCostPerSecond;

        [ProtoMember(375)]
        [Display(Name = "Allow Items in Stored Grids", Description = "When enabled, grids sent to storage are allowed to have items in their inventory.")]
        [Category("Others")]
        public bool GridStorageAllowsInventory { get => _GridStorageAllowsInventory; set => SetValue(ref _GridStorageAllowsInventory, value); }
        private bool _GridStorageAllowsInventory;

        [ProtoMember(394), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Allow Dampening to Hostile Grids", Description = "When enabled players will be allowed to use relative dampening on hostile grids.")]
        [Category("PvP")]
        public bool AllowDampeningToHostileGrids { get => _AllowDampeningToHostileGrids; set => SetValue(ref _AllowDampeningToHostileGrids, value); }
        private bool _AllowDampeningToHostileGrids;

        [ProtoMember(397), System.ComponentModel.DefaultValue(true)]
        [Display(Name = "Enable Jump Detection", Description = "When enabled, very large or heavy grids that use a Jump Drive may create temporary signatures at their exit location. The larger the grid, the farther away it can be detected.")]
        [Category("PvP")]
        public bool EnableJumpSignatures { get => _EnableJumpSignatures; set => SetValue(ref _EnableJumpSignatures, value); }
        private bool _EnableJumpSignatures = true;

        [ProtoMember(401), System.ComponentModel.DefaultValue(false)]
        [Display(Name = "Allow Gravity Drives", Description = "When enabled, Artificial Mass blocks and Space Balls can be influenced by artificial gravity.")]
        [Category("Others")]
        public bool AllowGravityDrives { get => _AllowGravityDrives; set => SetValue(ref _AllowGravityDrives, value); }
        private bool _AllowGravityDrives;

    }
}
