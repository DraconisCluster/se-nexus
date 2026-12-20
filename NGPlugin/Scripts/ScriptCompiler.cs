using Microsoft.CodeAnalysis;
using NexusAPI.Networking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using NLog;
using Torch.Utils;
using System.IO.Compression;
using NexusAPI.Scripts;
using System.Windows.Media;
using Torch.API.Managers;
using Torch.Server;
using Torch.Managers;
using NGPlugin.Config;

namespace NGPlugin.Scripts
{
    public class ScriptCompiler : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static Dictionary<string, CompiledScriptAPI> allScripts = new Dictionary<string, CompiledScriptAPI>();
        private static MetadataReference[] allReferences;
        private static List<string> localPlugins = new List<string>();
        private static string localPluginDir;

        public ScriptCompiler(TorchServer server)
        {
            PluginManager manager = server.Managers.GetManager<PluginManager>();
            localPluginDir = manager.PluginDir;

            AddLocalPluginReference("NexusAPI");
            AddLocalPluginReference("NGPlugin");
            ComputeAllReferences();

          

            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ScriptMessage, ProcessMessage);
        }

        public override void Started()
        {
            //This should be called/instigated after controller config
            ApplyReceivedScripts(ControllerConfig.GetAllScripts());
        }

        private void ProcessMessage(Msg received)
        {
            if (!received.GetMessage<AllScriptsMsg>(out AllScriptsMsg msg))
                return;

            ApplyReceivedScripts(msg);
        }

        public void ApplyReceivedScripts(AllScriptsMsg msg)
        {
            int compiledCount = 0;
            foreach (ScriptData scriptInfo in msg.compiledScripts)
            {
                if (allScripts.TryGetValue(scriptInfo.ScriptName, out CompiledScriptAPI existingScript))
                {
                    existingScript.Update(scriptInfo);
                    compiledCount++;
                }
                else
                {
                    var NewScript = new CompiledScriptAPI(scriptInfo);
                    bool result = NewScript.Compile(allReferences);
                    allScripts.Add(scriptInfo.ScriptName, NewScript);

                    if (result)
                        compiledCount++;
                }
            }

            Log.Info($"Compiled {compiledCount} out of {msg.compiledScripts.Count} received scripts!", Brushes.Coral);
        }



        public static bool TryGetScript(string scriptName, out CompiledScriptAPI script)
        {
            script = null;
            if (string.IsNullOrEmpty(scriptName))
                return false;

            if (!allScripts.TryGetValue(scriptName, out script))
                return false;
            
            //Sanity check. Shouldnt be able to compile with no references
            if (allReferences == null || allReferences.Length == 0)
                return false;



            if (!script.isCompiled || script.NeedsUpdate)
            {
                try
                {
                    bool value = script.Compile(allReferences);

                    return value;
                    
                }catch(Exception ex)
                {
                    Log.Fatal(ex);
                }
            }


            return script.isCompiled;
        }




        private List<MetadataReference> GetRequiredReferences()
        {
            List<MetadataReference> references = new List<MetadataReference>();
            HashSet<string> processedAssemblies = new HashSet<string>();
            var refs = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic);

          
            foreach (Assembly assemblyName in refs)
            {



                if (!assemblyName.IsDynamic && assemblyName.Location != null & string.Empty != assemblyName.Location)
                {
                    references.Add(MetadataReference.CreateFromFile(assemblyName.Location));
                }
            }


            return references;
        }



        public void AddLocalPluginReference(string name)
        {
            localPlugins.Add(name);
        }



        private void ComputeAllReferences()
        {
            //gets all posible refs from assembly
            List<MetadataReference> refs = GetRequiredReferences();


            if (!string.IsNullOrEmpty(localPluginDir))
            {
                var s = GetLocalPluginReferences();
                foreach (var found in s)
                {
                    refs.Add(MetadataReference.CreateFromImage(found));
                }
            }




            allReferences = refs.ToArray();
        }


        private List<byte[]> GetLocalPluginReferences()
        {
            List<byte[]> foundDlls = new List<byte[]>();
            var pluginItems = Directory.EnumerateFiles(localPluginDir, "*.zip").Union(Directory.EnumerateDirectories(localPluginDir));

            foreach (var item in pluginItems)
            {
                var path = Path.Combine(localPluginDir, item);
                var isZip = item.EndsWith(".zip", StringComparison.CurrentCultureIgnoreCase);


                if (isZip)
                {
                    using (var zipFile = ZipFile.OpenRead(item))
                    {
                        foreach (var entry in zipFile.Entries)
                        {
                            if (!entry.Name.EndsWith(".dll", StringComparison.CurrentCultureIgnoreCase))
                                continue;

                            string dllName = Path.GetFileNameWithoutExtension(entry.Name);
                           
                            if (!localPlugins.Contains(dllName))
                                continue;

                            using (var stream = entry.Open())
                            {
                                var data = stream.ReadToEnd((int)entry.Length);
                                foundDlls.Add(data);

                                Log.Warn($"Adding Reference: {entry}");
                            }
                        }
                    }
                }
                else
                {
                    var files = Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories).ToList();

                    foreach (var file in files)
                    {
                        if (!file.EndsWith(".dll", StringComparison.CurrentCultureIgnoreCase))
                            continue;


                        string dllName = Path.GetFileNameWithoutExtension(file);

                        if (!localPlugins.Contains(dllName))
                            continue;

                        using (var stream = File.OpenRead(file))
                        {
                            var data = stream.ReadToEnd();
                            foundDlls.Add(data);

                        }
                    }
                }

            }


            return foundDlls;
        }
    }
}
