using NGController.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace NGController.PluginAPI
{
    public class FolderPluginInstance : LoadedPlugin
    {
        private readonly string path;

        public FolderPluginInstance(Logger log, string path) : base(log)
        {
            this.path = path;
        }

        protected override bool TryLoadManifest(out ControllerPluginManifest manifest)
        {
            manifest = null;
            string manifestFile = Path.Combine(path, "manifest.xml");

            if (!File.Exists(manifestFile))
                return false;

            try
            {
                manifest = XMLSerializers.DeserializeXML<ControllerPluginManifest>(manifestFile);
                return true;
            }catch(Exception ex)
            {
                log.Fatal($"Attempted to load a plugin from {path} that has invalid manifest. Is this a torch plugin???");
                return false;
            }
        }

        protected override List<Assembly> LoadAssemblies()
        {
            List<Assembly> result = new List<Assembly>();
            foreach (string dll in Directory.EnumerateFiles(path, "*.dll"))
            {
                result.Add(Assembly.LoadFrom(dll));
            }
            return result;
        }
    }
}
