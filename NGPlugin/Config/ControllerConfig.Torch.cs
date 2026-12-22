using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using NGPlugin.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Torch;
using Torch.API.Managers;
using Torch.API.Plugins;
using Torch.API.WebAPI;
using Torch.Managers;
using Torch.Server;
using Torch.Server.Managers;
using Torch.Server.ViewModels;
using VRage.Game;

namespace NGPlugin.Config
{
    /// <summary>
    /// Torch side of <see cref="ControllerConfig"/>: applies the controller's settings to the Torch instance and
    /// manages its plugins.
    /// </summary>
    public static partial class ControllerConfig
    {
        #region Configuration Application

        /// <summary>
        /// Apply Torch server configurations from controller settings
        /// </summary>
        private static bool ApplyServerConfigs()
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
    }
}
