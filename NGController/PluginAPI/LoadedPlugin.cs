using Microsoft.Extensions.DependencyInjection;
using NGController.Services;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace NGController.PluginAPI
{
    public abstract class LoadedPlugin
    {
        protected readonly Logger log;
        protected Type pluginType;

        private List<Assembly> allPluginAssemblies = new List<Assembly>();
        private Assembly mainAssembly;

        public ControllerPluginAPI Instance { get; private set; }
        public ControllerPluginManifest Manifest { get; private set; } = null;

        public LoadedPlugin(Logger log)
        {
            this.log = log;
            AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
        }

        public bool TryLoadManifest()
        {
            if (TryLoadManifest(out ControllerPluginManifest manifest))
            {
                if (manifest.PluginName == null)
                {
                    manifest.PluginName = "Unknown Plugin";
                    log.Warn("A plugin was loaded with an invalid manifest: missing plugin name");
                }

                log.Warn($"Plugin {manifest.PluginName} has manifest! Controller Version: {NexusService.Version}");

                if (manifest.MinControllerVersion != null && manifest.MinControllerVersion < NexusService.Version)
                {
                    log.Error($"Plugin {manifest.PluginName} min controller version is {Manifest.MinControllerVersion}");
                    return false;
                }

                if (manifest.MaxControllerVersion != null && manifest.MaxControllerVersion > NexusService.Version)
                {
                    log.Error($"Plugin {manifest.PluginName} max controller version is {manifest.MaxControllerVersion}");
                    return false;
                }

                Manifest = manifest;
                return true;
            }

            return false;
        }

        private Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            if (args.RequestingAssembly == null || mainAssembly == null)
                return null;

            AssemblyName name = new AssemblyName(args.Name);

            // Check if the dependency is this plugin itself
            if (name.Name == mainAssembly.GetName().Name)
                return mainAssembly;

            // Ensure the request is from this plugin
            if (!allPluginAssemblies.Contains(args.RequestingAssembly))
                return null;

            // Find a dependency that matches this name
            foreach (Assembly a in allPluginAssemblies)
            {
                if(a.GetName().Name == name.Name)
                    return a;
            }
            return null;
        }

        protected abstract bool TryLoadManifest(out ControllerPluginManifest manifest);

        public bool TryLoad(IServiceCollection services)
        {
            try
            {
                allPluginAssemblies = LoadAssemblies();

                foreach (Assembly a in allPluginAssemblies)
                {
                    Type assemblyPluginType = a.GetTypes().FirstOrDefault(t => typeof(ControllerPluginAPI).IsAssignableFrom(t));
                    if (assemblyPluginType != null)
                    {
                        pluginType = assemblyPluginType;
                        mainAssembly = a;
                        Type type = pluginType;
                        services.AddSingleton(type);
                        // Same instance as a controller service, so the plugin gets StartService, StartNetworking and StopService.
                        // A plugin that fails to construct is logged and left out (null) instead of stopping the controller.
                        services.AddSingleton<ControllerServiceAPI>(sp =>
                        {
                            try { return (ControllerServiceAPI)sp.GetRequiredService(type); }
                            catch (Exception ex)
                            {
                                log.Error(ex, $"Plugin {Manifest.PluginName} failed to load and will not be started");
                                return null;
                            }
                        });
                        return true;
                    }
                }

                log.Error($"Unable to load plugin {Manifest.PluginName}, no plugin class found!");
                return false;
            }
            catch (Exception e)
            {
                log.Error(e, $"Unable to load plugin {Manifest.PluginName}!");
                allPluginAssemblies = new List<Assembly>();
                return false;
            }
        }

        protected abstract List<Assembly> LoadAssemblies();

        public void CreateService(IServiceProvider serviceProvider)
        {
            try
            {
                Instance = (ControllerPluginAPI)serviceProvider.GetService(pluginType);
            }
            catch (Exception ex)
            {
                log.Error(ex, $"Plugin {Manifest.PluginName} failed to load");
            }
        }
    }
}
