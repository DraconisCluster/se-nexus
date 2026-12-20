
using System;
using NexusAPI.Structures;

namespace NGPlugin.Config
{
    public class Configs : SharedViewModel
    {
        private string _ControllerIP = "127.0.0.1";
        public string ControllerIP { get => _ControllerIP; set => SetValue(ref _ControllerIP, value); }

        private ushort _SubscriberPort = 3100;
        public ushort SubscriberPort { get => _SubscriberPort; set => SetValue(ref _SubscriberPort, value); }

        private ushort _PublisherPort = 3101;
        public ushort PublisherPort { get => _PublisherPort; set => SetValue(ref _PublisherPort, value); }

        private ushort _ThisServersDirectComms;
        public ushort ThisServersDirectComms { get => _ThisServersDirectComms; set => SetValue(ref _ThisServersDirectComms, value); }

        private bool _debugMode = false;
        public bool debugMode { get => _debugMode; set => SetValue(ref _debugMode, value); }


        private byte _ServerID = 10;
        public byte ServerID { get => _ServerID; set => SetValue(ref _ServerID, value); }


        /* Controller Configs:
         * 
         * These are configs also defined in the controller config group. If we select none, they are configured here
         * 
         */

        private bool _EnableGridJumpWithSuits = true;
        public bool EnableGridJumpWithSuits { get => _EnableGridJumpWithSuits; set => SetValue(ref _EnableGridJumpWithSuits, value); }

        private bool _AllowInboundNPCs = false;
        public bool AllowInboundNPCs { get => _AllowInboundNPCs; set => SetValue(ref _AllowInboundNPCs, value); }

        private bool _AllowOutBoundNPCs = false;
        public bool AllowOutBoundNPCs { get => _AllowOutBoundNPCs; set => SetValue(ref _AllowOutBoundNPCs, value); }

        private bool _EnableServerAbbreviations = false;
        public bool EnableServerAbbreviations { get => _EnableServerAbbreviations; set => SetValue(ref _EnableServerAbbreviations, value); }

        private bool _EnableRespawnShare = false;
        public bool EnableRespawnShare { get => _EnableRespawnShare; set => SetValue(ref _EnableRespawnShare, value); }

        private bool _EnableRespawnSync = false;
        public bool EnableRespawnSync { get => _EnableRespawnSync; set => SetValue(ref _EnableRespawnSync, value); }

        private bool _EnableChatSync = false;
        public bool EnableChatSync { get => _EnableChatSync; set => SetValue(ref _EnableChatSync, value); }

        private string _MotdTitle = "";
        public string MotdTitle { get => _MotdTitle; set => SetValue(ref _MotdTitle, value); }

        private string _Motd = "";
        public string Motd { get => _Motd; set => SetValue(ref _Motd, value); }

        private bool _DisableCharacterCollisions = false;
        public bool DisableCharacterCollisions { get => _DisableCharacterCollisions; set => SetValue(ref _DisableCharacterCollisions, value); }

        private bool _WipeGridsInIncorrectSectorsOnStartup = false;
        public bool WipeGridsInIncorrectSectorsOnStartup { get => _WipeGridsInIncorrectSectorsOnStartup; set => SetValue(ref _WipeGridsInIncorrectSectorsOnStartup, value); }

        private bool _AutoYeetCorruptedEntities = false;
        public bool AutoYeetCorruptedEntities { get => _AutoYeetCorruptedEntities; set => SetValue(ref _AutoYeetCorruptedEntities, value); }


        private bool _EnableChatBroadcasterChannelEveryone = true;
        public bool EnableChatBroadcasterChannelEveryone { get => _EnableChatBroadcasterChannelEveryone; set => SetValue(ref _EnableChatBroadcasterChannelEveryone, value); }

        private bool _EnableActionRelaySync = true;
        public bool EnableActionRelaySync { get => _EnableActionRelaySync; set => SetValue(ref _EnableActionRelaySync, value); }

        private bool _TransferStaticGrids = false;
        public bool TransferStaticGrids { get => _TransferStaticGrids; set => SetValue(ref _TransferStaticGrids, value); }

        private string _NetworkEncryptionKey = new Guid().ToString();
        public string NetworkEncryptionKey { get => _NetworkEncryptionKey; set => SetValue(ref _NetworkEncryptionKey, value); }

        private bool _EnableNetworkEncryption = false;
        public bool EnableNetworkEncryption { get => _EnableNetworkEncryption; set => SetValue(ref _EnableNetworkEncryption, value); }

        private double _ClientBorderRaycastDistance = 10000;
        public double ClientBorderRaycastDistance { get => _ClientBorderRaycastDistance; set => SetValue(ref _ClientBorderRaycastDistance, value); }

        private bool _OverrideAutoServerListing = false; //Overrides the auto server listing option
        public bool OverrideAutoServerListing { get => _OverrideAutoServerListing; set => SetValue(ref _OverrideAutoServerListing, value); }

        private bool _HideFromServerList = false; //Overrides the auto server listing option
        public bool HideFromServerList { get => _HideFromServerList; set => SetValue(ref _HideFromServerList, value); }
    }
}
