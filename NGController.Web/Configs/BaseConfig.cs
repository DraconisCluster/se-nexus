using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using System;
using System.Collections.ObjectModel;
using NexusAPI.Attributes;
using System.Linq;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class BaseConfig : ConfigModelBase
    {
        private Guid _ControllerLicense = Guid.Empty;
        public Guid ControllerLicense { get => _ControllerLicense; set => SetValue(ref _ControllerLicense, value); }

        private string _CommunityName = "";
        public string CommunityName { get => _CommunityName; set => SetValue(ref _CommunityName, value); }

        private ulong _DiscordOwnerID;
        public ulong DiscordOwnerID { get => _DiscordOwnerID; set => SetValue(ref _DiscordOwnerID, value); }

        private bool _ActivationEula = false;
        public bool ActivationEula { get => _ActivationEula; set => SetValue(ref _ActivationEula, value); }


        private ushort _SubSyncPort = 3100;
        public ushort SubSyncPort { get => _SubSyncPort; set => SetValue(ref _SubSyncPort, value); }

        private ushort _PubSyncPort = 3101;
        public ushort PubSyncPort { get => _PubSyncPort; set => SetValue(ref _PubSyncPort, value); }

        private ushort _DirectCommsPort = 3102;
        public ushort DirectCommsPort { get => _DirectCommsPort; set => SetValue(ref _DirectCommsPort, value); }

        private string _NetworkEncryptionKey = new Guid().ToString();
        public string NetworkEncryptionKey { get => _NetworkEncryptionKey; set => SetValue(ref _NetworkEncryptionKey, value); }

        private bool _EnableNetworkEncryption = false;
        public bool EnableNetworkEncryption { get => _EnableNetworkEncryption; set => SetValue(ref _EnableNetworkEncryption, value); }


        private string _SQLHost = "localhost";
        public string SQLHost { get => _SQLHost; set => SetValue(ref _SQLHost, value); }


        private int _SQLPort = 5432;
        public int SQLPort { get => _SQLPort; set => SetValue(ref _SQLPort, value); }


        private string _SQLDatabase = "ControllerData";
        public string SQLDatabase { get => _SQLDatabase; set => SetValue(ref _SQLDatabase, value); }

        private string _SQLUsername = "postgres";
        public string SQLUsername { get => _SQLUsername; set => SetValue(ref _SQLUsername, value); }

        private string _SQLPassword = "defaultpass";
        public string SQLPassword { get => _SQLPassword; set => SetValue(ref _SQLPassword, value); }




        private ObservableCollection<Cluster> _ConfiguredClusters = new ObservableCollection<Cluster>();
        public ObservableCollection<Cluster> ConfiguredClusters { get => _ConfiguredClusters; set => SetValue(ref _ConfiguredClusters, value); }

        private ObservableCollection<Server> _ConfiguredServers = new ObservableCollection<Server>();
        public ObservableCollection<Server> ConfiguredServers { get => _ConfiguredServers; set => SetValue(ref _ConfiguredServers, value); }

        private ObservableCollection<Sector> _ConfiguredSectors = new ObservableCollection<Sector>();
        public ObservableCollection<Sector> ConfiguredSectors { get => _ConfiguredSectors; set => SetValue(ref _ConfiguredSectors, value); }


        private ObservableCollection<ServerConfigGroup> _ConfiguredSettings = new ObservableCollection<ServerConfigGroup>();
        public ObservableCollection<ServerConfigGroup> ConfiguredSettings { get => _ConfiguredSettings; set => SetValue(ref _ConfiguredSettings, value); }


        private ObservableCollection<Gate> _ConfiguredGates = new ObservableCollection<Gate>();
        public ObservableCollection<Gate> ConfiguredGates { get => _ConfiguredGates; set => SetValue(ref _ConfiguredGates, value); }


        private ObservableCollection<Lobby> _ConfiguredLobbies = new ObservableCollection<Lobby>();
        public ObservableCollection<Lobby> ConfiguredLobbies { get => _ConfiguredLobbies; set => SetValue(ref _ConfiguredLobbies, value); }


        private ObservableCollection<WarpData> _ConfiguredWarps = new ObservableCollection<WarpData>();
        public ObservableCollection<WarpData> ConfiguredWarps { get => _ConfiguredWarps; set => SetValue(ref _ConfiguredWarps, value); }


        private bool _DebugMode = true;
        public bool DebugMode { get => _DebugMode; set => SetValue(ref _DebugMode, value); }


        private ushort _MaxSandboxBackups = 25;
        public ushort MaxSandboxBackups { get => _MaxSandboxBackups; set => SetValue(ref _MaxSandboxBackups, value); }

        private ushort _BackupSaveTimeIntervalMin = 30;
        public ushort BackupSaveTimeIntervalMin { get => _BackupSaveTimeIntervalMin; set => SetValue(ref _BackupSaveTimeIntervalMin, value); }







        //[Obsolete]
        //public string TargetSQL { get; set; }

        /// XML deserialization does not raise CollectionChanged, so loaded children must be attached to the root explicitly.
        public void AttachLoadedChildren()
        {
            Adopt(ConfiguredClusters);
            Adopt(ConfiguredServers);
            Adopt(ConfiguredSectors);
            Adopt(ConfiguredSettings);
            Adopt(ConfiguredGates);
            Adopt(ConfiguredLobbies);
        }

        private void Adopt(IEnumerable<ConfigModelBase> items)
        {
            foreach (var item in items)
                item.ParentModel = this;
        }

        public override void attachCollectionsChanged()
        {
            ConfiguredClusters.CollectionChanged += this.Items_CollectionChanged;
            ConfiguredServers.CollectionChanged += this.Items_CollectionChanged;
            ConfiguredSectors.CollectionChanged += this.Items_CollectionChanged;
            ConfiguredSettings.CollectionChanged += this.Items_CollectionChanged;
            ConfiguredGates.CollectionChanged += this.Items_CollectionChanged;
            ConfiguredWarps.CollectionChanged += this.Items_CollectionChanged;

            ConfiguredSettings.CollectionChanged += ConfiguredSettings_CollectionChanged;

        }

        private void ConfiguredSettings_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            /* Make sure to update the ushort selectedconfiggroup on removed */

            if(e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Remove)
                VerifyServerConfigGroups();
        }

        private void VerifyServerConfigGroups()
        {
            foreach(var item in ConfiguredServers)
            {
                if (item.SelectedConfigGroup != 1 && !ConfiguredSettings.Any(x => x.ID == item.SelectedConfigGroup))
                    item.SelectedConfigGroup = 0;
            }
        }


        #region XMLIgnore

        /*  Region is for global configs that do not need to be saved to file. IE non-retained variables
         * 
         * 
         */


        #endregion

    }
}
