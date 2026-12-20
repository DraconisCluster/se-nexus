using NexusAPI.ConfigAPI;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Scripts;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Utilities;
using NLog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Media;
using Torch;
using Torch.API.Managers;
using Torch.API.Plugins;
using Torch.API.WebAPI;
using Torch.Managers;
using Torch.Server;
using Torch.Server.Managers;
using Torch.Server.ViewModels;
using VRage.Game;
using NGPlugin.SyncComponents.Gameplay;

namespace NGPlugin.Config
{
    /// <summary>
    /// Centralized configuration management for the entire plugin.
    /// Retrieves all server configurations from the controller and applies them to the plugin.
    /// </summary>
    public static class ControllerConfig
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        #region Static Fields

        // Server Configuration
        private static ServerAPI thisServer;
        private static ConfigGroupData thisConfig;

        // Global Configuration Lists
        public static List<ClusterAPI> clusterAPIs = new List<ClusterAPI>();
        public static List<ServerAPI> serverAPIs = new List<ServerAPI>();
        public static List<SectorAPI> sectorAPIs = new List<SectorAPI>();
        public static List<ConfigGroupData> configGroupAPIs = new List<ConfigGroupData>();
        public static AllScriptsMsg allScripts;
        private static List<GateAPI> GateAPIs = new List<GateAPI>();
        private static List<WarpData> WarpAPIs = new List<WarpData>();

        // Server Properties
        public static ServerType ThisServerType { get; private set; }

        #endregion

        #region Main Entry Point

        /// <summary>
        /// Main method to request and apply all configs from controller
        /// </summary>
        public static bool RequestConfigs()
        {
            Log.Info("Requesting Configs from Controller...", Brushes.DarkOrange);
            ConfigRequest request = new ConfigRequest();
            while (true)
            {
                try
                {
                    bool result = AsyncInvoke.InvokeSync(() => request.DirectSendToController(DirectMsgType.ConfigsRequest, ProcessConfigResponse));
                    if (!result)
                        continue;

                    // Apply received configurations
                    if (thisConfig != null)
                    {
                        OrganizeConfigs();
                        ApplyPluginConfigs();
                        ApplyTorchConfigs();
                    }
                    else
                    {
                        Log.Info("Server is not configured using config groups... Skipping Torch Configs!", Brushes.DarkOrange);
                    }

                    // Setup world regions and gates
                    RegionHandler.SetupRegions();

                    WarpSync.SetupWarps(WarpAPIs);
                    // Setup gates from config
                    GateSync.SetupGates(GateAPIs);

                    return true;
                }
                catch (Exception ex)
                {
                    Log.Fatal(ex);
                }
                finally
                {
                    Thread.Sleep(2000);
                }
            }
        }

        public static AllScriptsMsg GetAllScripts()
        {
            return allScripts;
        }

        #endregion

        #region Config Processing

        /// <summary>
        /// Process the response from controller and deserialize all configurations
        /// </summary>
        private static bool ProcessConfigResponse(Msg msg, bool success)
        {
            if (!success)
            {
                Log.Fatal("FAILED TO COMMUNICATE WITH CONTROLLER! CHECK CONFIGS AND NETWORKING");
                return false;
            }

            if (!msg.GetMessage(out ConfigRequest allConfigs))
                return false;

            if (DeserializeConfigs(allConfigs))
            {
                Log.Warn("CONTROLLER HAS NOT BEEN CONFIGURED");
                return false;
            }

            // Validate server configuration
            if (!serverAPIs.TryFind(x => x.ServerID == Main.Config.ServerID, out thisServer))
            {
                Log.Fatal($"FAILED TO FIND A SERVER THAT HAS BEEN CONFIGURED WITH ID {Main.Config.ServerID}");
                return false;
            }

            if (thisServer.SelectedConfigGroup != 1 && !configGroupAPIs.TryFind(x => x.ID == thisServer.SelectedConfigGroup, out thisConfig))
            {
                Log.Fatal($"FAILED TO FIND A CONFIG GROUP THAT HAS ID {thisServer.SelectedConfigGroup}! IS THIS SERVER MISSING A CONFIG GROUP?");
                return false;
            }

            if (serverAPIs.TryFind(x => x.SectorType == ServerType.SyncedSectored && x.OnClusterID == 0, out ServerAPI failure))
            {
                Log.Fatal($"SERVER ID {failure.ServerID} IS SECTORED BUT IS UNASSIGNED TO A CONFIGURED CLUSTER");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Deserialize all configurations from controller response
        /// </summary>
        public static bool DeserializeConfigs(ConfigRequest configs)
        {
            clusterAPIs = configs._clusterAPIs.Select(x => new ClusterAPI(x)).ToList();
            serverAPIs = configs._serverAPIs.Select(x => new ServerAPI(x)).ToList();
            sectorAPIs = GetSectorData(configs._sectorAPIs);
            configGroupAPIs = configs._configGroupAPIs.ToList();
            allScripts = configs._allScripts;
            GateAPIs = configs._gateAPIs.Select(x => new GateAPI(x)).ToList();
            WarpAPIs = configs._warpAPIs.ToList();

            configs = null;

            return serverAPIs.Count == 0 || configGroupAPIs.Count == 0;
        }

        #endregion

        #region Configuration Application

        /// <summary>
        /// Organize server-specific configurations
        /// </summary>
        private static void OrganizeConfigs()
        {
            ThisServerType = thisServer.SectorType;
        }

        /// <summary>
        /// Apply plugin-specific configurations
        /// </summary>
        private static void ApplyPluginConfigs()
        {
            Main.Config.AllowInboundNPCs = thisConfig.AllowInboundNPCs;
            Main.Config.AllowOutBoundNPCs = thisConfig.AllowOutboundNPCs;

            Main.Config.EnableGridJumpWithSuits = thisConfig.JumpWithSuits;
            Main.Config.EnableRespawnShare = thisConfig.RespawnShare;
            Main.Config.EnableRespawnSync = thisConfig.RespawnSyncEnabled;
            Main.Config.EnableChatSync = thisConfig.ChatSyncEnabled;
            Main.Config.EnableServerAbbreviations = thisConfig.UseServerAbbreviations;
            Main.Config.ClientBorderRaycastDistance = thisConfig.ClientBorderRaycastDistance;

            Main.Config.Motd = thisConfig.Motd;
            Main.Config.MotdTitle = thisConfig.MotdTitle;
        }

        /// <summary>
        /// Apply Torch server configurations from controller settings
        /// </summary>
        private static bool ApplyTorchConfigs()
        {
            InstanceManager manager = Main.ServerInstance.DedicatedInstance;
            PluginManager pManager = Main.ServerInstance.Managers.GetManager<PluginManager>();
            InstanceManager IManager = Main.ServerInstance.Managers.GetManager<InstanceManager>();

            // Configure instance name
            string InstanceName = $"{thisServer.Name} [{thisServer.ServerID.ToString()}]";
            ITorchConfig torchConfig = Main.ServerInstance.Config;
            bool InstanceRenamed = false;

            if (torchConfig.InstanceName != InstanceName)
            {
                InstanceRenamed = true;
                torchConfig.InstanceName = InstanceName;
            }

            // Configure session settings
            MyObjectBuilder_SessionSettings settings = new MyObjectBuilder_SessionSettings();
            MovePropertiesAndFields(thisConfig.GameSettings, settings);

            torchConfig.Autostart = thisConfig.AutoStart;
            torchConfig.RestartOnCrash = thisConfig.RestartOnCrash;
            torchConfig.EnableWhitelist = thisConfig.EnableWhitelist;
            torchConfig.GetTorchUpdates = thisConfig.GetAutoUpdates;
            torchConfig.GetPluginUpdates = thisConfig.GetPluginUpdates;

            manager.DedicatedConfig.SessionSettings = new Torch.Server.ViewModels.SessionSettingsViewModel(settings);
            manager.DedicatedConfig.SessionSettings.OnlineMode = (MyOnlineModeEnum)((int)thisConfig.GameSettings.OnlineMode);
            manager.DedicatedConfig.SessionSettings.GameMode = (VRage.Library.Utils.MyGameModeEnum)thisConfig.GameSettings.GameMode;

            manager.DedicatedConfig.ServerName = thisServer.Name;
            manager.DedicatedConfig.WorldName = thisServer.Name;
            manager.DedicatedConfig.ServerDescription = thisConfig.ServerDescription;
            manager.DedicatedConfig.Port = thisServer.GamePort;

            manager.DedicatedConfig.SessionSettings.RefreshModel();
            manager.DedicatedConfig.Mods.Clear();

            // Configure mods
            foreach (var mod in thisConfig.ConfiguredMods)
            {
                MyObjectBuilder_Checkpoint.ModItem item = new MyObjectBuilder_Checkpoint.ModItem(mod.modID, "Steam");
                ModItemInfo newMod = new ModItemInfo(item);
                manager.DedicatedConfig.Mods.Add(newMod);
            }

            AsyncInvoke.InvokeSync(() => manager.DedicatedConfig.UpdateAllModInfosAsync());
            manager.DedicatedConfig.Save();

            if (pManager == null)
            {
                Log.Error("PLUGIN MANAGER IS NULL");
                return false;
            }

            // Manage plugin installations
            ManagePlugins(pManager);

            torchConfig.Save();
            IManager.SaveConfig();

            bool NeedsRestart = ValidatePluginsDownloaded() || InstanceRenamed;
            if (NeedsRestart)
                RestartApplication();

            return true;
        }

        #endregion

        #region Plugin Management

        /// <summary>
        /// Add or remove plugins based on controller configuration
        /// </summary>
        private static void ManagePlugins(PluginManager pManager)
        {
            // Remove plugins not in config
            List<KeyValuePair<Guid, ITorchPlugin>> removedPlugins = new List<KeyValuePair<Guid, ITorchPlugin>>();
            foreach (Guid plugin in TorchBase.Instance.Config.Plugins)
            {
                // Skip Nexus Global plugin
                if (plugin == Guid.Parse("28a12184-0422-43ba-a6e6-2e228611cca6"))
                    continue;

                bool result = thisConfig.SelectedTorchPlugins.Any(x => x.PluginGUID == plugin);
                if (!result && pManager.Plugins != null)
                {
                    var t = pManager.Plugins.FirstOrDefault(x => x.Key == plugin);
                    if (t.Value == null)
                        t = new KeyValuePair<Guid, ITorchPlugin>(plugin, null);

                    removedPlugins.Add(t);
                }
            }

            foreach (var pair in removedPlugins)
                RemovePlugin(pair);

            // Add new plugins from config
            List<PluginItemData> addPlugins = new List<PluginItemData>();
            foreach (var plugin in thisConfig.SelectedTorchPlugins)
            {
                bool result = pManager.Plugins.Any(x => x.Key == plugin.PluginGUID);
                bool verifyFailedToLoad = TorchBase.Instance.Config.Plugins.Any(x => x == plugin.PluginGUID);

                if (!result && !verifyFailedToLoad)
                    addPlugins.Add(plugin);
            }

            foreach (var pair in addPlugins)
                AddPlugin(pair);
        }

        /// <summary>
        /// Remove a plugin from Torch
        /// </summary>
        private static void RemovePlugin(KeyValuePair<Guid, ITorchPlugin> kvp)
        {
            Main.ServerInstance.Config.Plugins.Remove(kvp.Key);
            TorchBase.Instance.Config.Plugins.Remove(kvp.Key);

            if (kvp.Value != null)
            {
                string path = $"Plugins\\{kvp.Value.Name}.zip";
                if (File.Exists(path))
                    File.Delete(path);

                Log.Info($"Uninstalled {kvp.Value.Name}");
                return;
            }

            Log.Info($"Uninstalled {kvp.Key}");
        }

        /// <summary>
        /// Add a plugin to Torch configuration
        /// </summary>
        private static void AddPlugin(PluginItemData plugin)
        {
            try
            {
                bool value = AsyncInvoke.InvokeSync(() => PluginQuery.Instance.DownloadPlugin(plugin.PluginGUID));

                Guid pluginGUID = plugin.PluginGUID;
                if (!Main.ServerInstance.Config.Plugins.Contains(pluginGUID))
                    Main.ServerInstance.Config.Plugins.Add(pluginGUID);

                if (value)
                {
                    Log.Info($"Successfully downloaded plugin {plugin.PluginGUID}");
                }
                else
                {
                    Log.Error($"Failed to download plugin {plugin.PluginGUID}");
                }
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }
        }

        /// <summary>
        /// Validate that all configured plugins have been downloaded
        /// </summary>
        private static bool ValidatePluginsDownloaded()
        {
            var pluginmanager = TorchServer.Instance.Managers.GetManager<PluginManager>();
            var loadedList = pluginmanager.Plugins;

            bool needsRestart = false;
            foreach (var savedPlugin in TorchBase.Instance.Config.Plugins)
            {
                if (!loadedList.ContainsKey(savedPlugin))
                {
                    bool value = AsyncInvoke.InvokeSync(() => PluginQuery.Instance.DownloadPlugin(savedPlugin));
                    if (value)
                        needsRestart = true;
                }
            }

            return needsRestart;
        }

        /// <summary>
        /// Restart the application to apply plugin changes
        /// </summary>
        private static void RestartApplication()
        {
            Log.Warn("PLUGINS OR SETTINGS WERE UPDATED! RESTART IN 10 SECS!");
            Thread.Sleep(10000);

            string currentAssembly = Assembly.GetEntryAssembly().Location;
            Process.Start(currentAssembly, ((TorchConfig)Main.ServerInstance.Config).ToString());
            Environment.Exit(0);
        }

        #endregion

        #region Utility Methods

        /// <summary>
        /// Convert sector data array to appropriate sector API types
        /// </summary>
        private static List<SectorAPI> GetSectorData(SectorData[] data)
        {
            List<SectorAPI> sectorAPIs = new List<SectorAPI>();
            foreach (SectorData sectorData in data)
            {
                switch (sectorData.SectorShape)
                {
                    case SectorShapeEnum.Sphere:
                        sectorAPIs.Add(new SphereSector(sectorData));
                        break;

                    case SectorShapeEnum.Cuboid:
                        sectorAPIs.Add(new BoxSector(sectorData));
                        break;

                    case SectorShapeEnum.Torus:
                        sectorAPIs.Add(new TorusSector(sectorData));
                        break;

                    default:
                        break;
                }
            }

            return sectorAPIs;
        }

        /// <summary>
        /// Move properties and fields from source object to destination object with type matching
        /// </summary>
        private static void MovePropertiesAndFields(object source, object destination)
        {
            Type sourceType = source.GetType();
            Type destinationType = destination.GetType();

            PropertyInfo[] sourceProperties = sourceType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            FieldInfo[] sourceFields = sourceType.GetFields(BindingFlags.Public | BindingFlags.Instance);

            // Copy properties
            foreach (PropertyInfo sourceProperty in sourceProperties)
            {
                PropertyInfo destinationProperty = destinationType.GetProperty(sourceProperty.Name, BindingFlags.Public | BindingFlags.Instance);
                FieldInfo destinationField = destinationType.GetField(sourceProperty.Name, BindingFlags.Public | BindingFlags.Instance);

                object value = sourceProperty.GetValue(source);

                if (destinationProperty != null)
                {
                    if (DoesTypeMatch(destinationProperty.PropertyType, sourceProperty.PropertyType, ref value))
                    {
                        destinationProperty.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceProperty.PropertyType.FullName} does not match {destinationProperty.PropertyType.FullName} ");
                    }
                }

                if (destinationField != null)
                {
                    if (DoesTypeMatch(destinationField.FieldType, sourceProperty.PropertyType, ref value))
                    {
                        destinationField.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceProperty.PropertyType.FullName} does not match {destinationField.FieldType.FullName} ");
                    }
                }
            }

            // Copy fields
            foreach (FieldInfo sourceField in sourceFields)
            {
                FieldInfo destinationField = destinationType.GetField(sourceField.Name, BindingFlags.Public | BindingFlags.Instance);
                PropertyInfo destinationProperty = destinationType.GetProperty(sourceField.Name, BindingFlags.Public | BindingFlags.Instance);
                object value = sourceField.GetValue(source);

                if (destinationField != null)
                {
                    if (DoesTypeMatch(destinationField.FieldType, sourceField.FieldType, ref value))
                    {
                        destinationField.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceField.FieldType.FullName} does not match {destinationProperty.PropertyType.FullName} ");
                    }
                }

                if (destinationProperty != null)
                {
                    if (DoesTypeMatch(destinationProperty.PropertyType, sourceField.FieldType, ref value))
                    {
                        destinationProperty.SetValue(destination, value);
                        continue;
                    }
                    else
                    {
                        Log.Warn($"Expected config type {sourceField.FieldType.FullName} does not match {destinationField.FieldType.FullName} ");
                    }
                }
            }
        }

        /// <summary>
        /// Check if source type can be converted to destination type
        /// </summary>
        private static bool DoesTypeMatch(Type destination, Type source, ref object sourceValue)
        {
            if (source == destination)
                return true;

            if (destination.IsEnum)
            {
                Type destinationUnderlying = Enum.GetUnderlyingType(destination);

                Type sourceUnderlying;
                object underlyingValue;
                if (source.IsEnum)
                {
                    sourceUnderlying = Enum.GetUnderlyingType(source);
                    underlyingValue = Convert.ChangeType(sourceValue, sourceUnderlying);
                }
                else
                {
                    sourceUnderlying = source;
                    underlyingValue = sourceValue;
                }

                if (destinationUnderlying == sourceUnderlying && destination.IsEnumDefined(underlyingValue))
                {
                    sourceValue = Enum.ToObject(destination, underlyingValue);
                    return true;
                }
                return false;
            }

            if (source.IsGenericType && source.GetGenericTypeDefinition() == typeof(SerializableDictionary<,>))
            {
                Type dictTargetType = typeof(VRage.Serialization.SerializableDictionary<,>).MakeGenericType(source.GetGenericArguments());
                if (dictTargetType == destination)
                {
                    try
                    {
                        object sourceDictionary = source.GetProperty("Dictionary").GetValue(sourceValue);
                        sourceValue = Activator.CreateInstance(dictTargetType, sourceDictionary);
                        return true;
                    }
                    catch (Exception e)
                    {
                        Log.Error(e, "Cannot set config value of type SerializableDictionary because of an error");
                    }
                    return false;
                }
            }

            return destination.IsAssignableFrom(source);
        }

        #endregion
    }
}
