using NLog;
using System;
using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using NGController.Logging;

namespace NGController.PluginAPI
{

    public class PluginLoader
    {
        /*  This class loads all plugins in the directory and gets their service API so other plugins can reference it
         * 
         * 
         * 
         * 
         */


        private static Logger log = LogManager.GetCurrentClassLogger();
        public ObservableCollection<LoadedPlugin> AllLoadedPlugins { get; } = new ObservableCollection<LoadedPlugin>();

        public string PluginsPath { get; }

        public PluginLoader(string _PluginsPath) 
        {
            PluginsPath = _PluginsPath;
            Directory.CreateDirectory(PluginsPath);
        }

        private IEnumerable<LoadedPlugin> FindPlugins()
        {
            foreach(string dir in Directory.EnumerateDirectories(PluginsPath))
                yield return new FolderPluginInstance(log, dir);
            foreach (string zip in Directory.EnumerateFiles(PluginsPath, "*.zip"))
                yield return new ZipPluginInstance(log, zip);
        }


        public void LoadAllPlugins(IServiceCollection services)
        {
            log.Info($"Loading Plugins from: {PluginsPath}", LogColor.Orange);
            foreach (LoadedPlugin plugin in FindPlugins())
            {
                if(plugin.TryLoadManifest() && plugin.TryLoad(services))
                    AllLoadedPlugins.Add(plugin);
            }
        }


        /* Start the plugins by calling getType(); */
        public void StartAllPlugins(IServiceProvider allServices)
        {
            foreach (var plugin in AllLoadedPlugins)
            {
                plugin.CreateService(allServices);
                log.Info($"Started {plugin.GetType()}");
            }
        }


    }
}
