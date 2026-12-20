using NGController.Utils;
using NLog;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO.Compression;
using System.IO;

namespace NGController.PluginAPI
{
    public class ZipPluginInstance : LoadedPlugin
    {
        private readonly string zip;

        public ZipPluginInstance(Logger log, string zip) : base(log)
        {
            this.zip = zip;
        }

        protected override bool TryLoadManifest(out ControllerPluginManifest manifest)
        {
            manifest = null;
            using (ZipArchive archive = new ZipArchive(File.OpenRead(zip), ZipArchiveMode.Read))
            {
                ZipArchiveEntry zipManifest = archive.GetEntry("manifest.xml");
                if (zipManifest == null)
                    return false;

                manifest = XMLSerializers.DeserializeXML<ControllerPluginManifest>(zipManifest.Open());
                return true;
            }
        }

        protected override List<Assembly> LoadAssemblies()
        {
            List<Assembly> result = new List<Assembly>();

            using (ZipArchive archive = new ZipArchive(File.OpenRead(zip), ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (!entry.Name.EndsWith(".dll", StringComparison.InvariantCultureIgnoreCase))
                        continue;

                    //if (loaded.Any(a => entry.Name.Contains(a.GetName().Name)))

                    byte[] rawAssembly;
                    using (Stream stream = entry.Open())
                    {
                        rawAssembly = CopyToMemory(stream);
                    }

                    Assembly a;
                    byte[] rawDebugSymbols = null;
                    ZipArchiveEntry debugSymbols = archive.GetEntry(Path.ChangeExtension(entry.FullName, "pdb"));
                    if (debugSymbols != null)
                    {
                        using (Stream stream = entry.Open())
                        {
                            rawDebugSymbols = CopyToMemory(stream);
                        }

                        a = Assembly.Load(rawAssembly, rawDebugSymbols);
                    }
                    else
                    {
                        a = Assembly.Load(rawAssembly);
                    }

                    result.Add(a);
                }
            }

            return result;
        }

        private byte[] CopyToMemory(Stream s)
        {
            using (MemoryStream mem = new MemoryStream())
            {
                s.CopyTo(mem);
                mem.Position = 0;
                return mem.ToArray();
            }
        }
    }
}
