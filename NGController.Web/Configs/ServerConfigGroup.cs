using NexusAPI.Attributes;
using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using ProtoBuf;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class ServerConfigGroup : ConfigModelBase
    {
        private ConfigGroupData _data = new ConfigGroupData();

        public override void attachCollectionsChanged()
        {
            ConfiguredMods.CollectionChanged += this.Items_CollectionChanged;
            SelectedTorchPlugins.CollectionChanged += this.Items_CollectionChanged;
           
            //Console.WriteLine($"$PARRRENNT: {GameSettings.ParentModel == null}");

        }


        public ServerConfigGroup()
        {
            _configuredMods.CollectionChanged += ModsChanged;
            _selectedTorchPlugins.CollectionChanged += PluginsChanged;
            GameSettings.ParentModel = this;
        }

        public ServerConfigGroup(ConfigGroupData data)
        {
            this._data = data;

            _configuredMods.CollectionChanged += ModsChanged;
            _selectedTorchPlugins.CollectionChanged += PluginsChanged;
            GameSettings.ParentModel = this;
        }

        public ConfigGroupData Serializable => _data;

        public string GroupName 
        { 
            get => _data.GroupName; 
            set => SetValue(x => _data.GroupName = x, value); 
        }


        private ObservableCollection<ModItem> _configuredMods = new ObservableCollection<ModItem>();
        public ObservableCollection<ModItem> ConfiguredMods 
        { 
            get => _configuredMods;
            set
            {
                _configuredMods.CollectionChanged -= ModsChanged;
                SetValue(ref _configuredMods, value);
                ModsChanged(null, null);
                _configuredMods.CollectionChanged += ModsChanged;
            }
        }
        private void ModsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _data.ConfiguredMods = _configuredMods.Select(x => x.Serializable).ToArray();
        }


        public GameSessionSettings GameSettings
        {
            get => _data.GameSettings; 
            set => SetValue(x => _data.GameSettings = x, value);
        }


        private ObservableCollection<PluginItem> _selectedTorchPlugins = new ObservableCollection<PluginItem>();
        public ObservableCollection<PluginItem> SelectedTorchPlugins
        {
            get => _selectedTorchPlugins;
            set
            {
                _selectedTorchPlugins.CollectionChanged -= PluginsChanged;
                SetValue(ref _selectedTorchPlugins, value);
                PluginsChanged(null, null);
                _selectedTorchPlugins.CollectionChanged += PluginsChanged;

            }
        }
        private void PluginsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            _data.SelectedTorchPlugins = _selectedTorchPlugins.Select(x => x.Serializable).ToArray();
        }




        //ID
        public ushort ID
        {
            get => _data.ID; 
            set => SetValue(x => _data.ID = x, value);
        }




        /* Torch shit */
        public bool AutoStart
        {
            get => _data.AutoStart; 
            set => SetValue(x => _data.AutoStart = x, value);
        }


        public bool RestartOnCrash
        {
            get => _data.RestartOnCrash; 
            set => SetValue(x => _data.RestartOnCrash = x, value);
        }


        public bool EnableWhitelist
        {
            get => _data.EnableWhitelist; 
            set => SetValue(x => _data.EnableWhitelist = x, value);
        }


        public bool GetAutoUpdates
        {
            get => _data.GetAutoUpdates; 
            set => SetValue(x => _data.GetAutoUpdates = x, value);
        }
        
        public bool GetPluginUpdates
        {
            get => _data.GetPluginUpdates; 
            set => SetValue(x => _data.GetPluginUpdates = x, value);
        }


        public string ServerDescription
        {
            get => _data.ServerDescription; 
            set => SetValue(x => _data.ServerDescription = x, value);
        }

        public string Motd
        {
            get => _data.Motd;
            set => SetValue(x => _data.Motd = x, value);
        }

        public string MotdTitle
        {
            get => _data.MotdTitle;
            set => SetValue(x => _data.MotdTitle = x, value);
        }




        /* Nexus shit */

        public bool AllowInboundNPCs
        {
            get => _data.AllowInboundNPCs; 
            set => SetValue(x => _data.AllowInboundNPCs = x, value);
        }

        public bool AllowOutboundNPCs
        {
            get => _data.AllowOutboundNPCs; 
            set => SetValue(x => _data.AllowOutboundNPCs = x, value);
        }

        public bool ChatSyncEnabled
        {
            get => _data.ChatSyncEnabled; 
            set => SetValue(x => _data.ChatSyncEnabled = x, value);
        }

        public bool RespawnSyncEnabled
        {
            get => _data.RespawnSyncEnabled; 
            set => SetValue(x => _data.RespawnSyncEnabled = x, value);
        }

        public bool RespawnShare
        {
            get => _data.RespawnShare; 
            set => SetValue(x => _data.RespawnShare = x, value);
        }

        public bool JumpWithSuits
        {
            get => _data.JumpWithSuits; 
            set => SetValue(x => _data.JumpWithSuits = x, value);
        }

        public bool UseServerAbbreviations
        {
            get => _data.UseServerAbbreviations; 
            set => SetValue(x => _data.UseServerAbbreviations = x, value);
        }

        public bool EnabledSunRotationSync
        {
            get => _data.EnabledSunRotationSync; 
            set => SetValue(x => _data.EnabledSunRotationSync = x, value);
        }

        public double ClientBorderRaycastDistance
        {
            get => _data.ClientBorderRaycastDistance;
            set => SetValue(x => _data.ClientBorderRaycastDistance = x, value);
        }


        /* SunRotationSync Stuff */
        public int CurrentSunTick = 0;

    }
}
