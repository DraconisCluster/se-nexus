using NexusAPI.Messages;
using NexusAPI.Networking;
using NLog;
using System.Collections.ObjectModel;
using NexusAPI.Utilities;
using NexusAPI.Scripts;
using NexusAPI.Structures;
using NGController.Configs;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Linq;
using NGController.Scripts;

namespace NGController.Services
{
    public class ScriptService : ControllerServiceAPI
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        /*  Script service manages all scripts being sent by the controller
         * 
         * 
         */

        public string ScriptsFolder { get; }
        public string PrefabsFolder { get; }

        public ObservableCollection<string> prefabShips { get; } = [];
        private readonly Dictionary<string, byte[]> shipPrefabs = [];
      
        public ScriptsConfig Configs => _AppConfigs?.Data;
        private readonly SharedPersistent<ScriptsConfig> _AppConfigs;
        public const string ScriptFilter = "*.txt";
        public bool Initialized { get; private set; } = false;
        private bool closing = false;


        private FileSystemWatcher _scriptWatcher;
        private FileSystemWatcher _prefabWatcher;


        public ScriptService() 
        {

            ScriptsFolder = Path.Combine(ControllerConfigService.ApplicationLocation, "Scripts");
            PrefabsFolder = Path.Combine(ControllerConfigService.ApplicationLocation, "Prefabs");


            Directory.CreateDirectory(ScriptsFolder);
            Directory.CreateDirectory(PrefabsFolder);
            _AppConfigs = SharedPersistent<ScriptsConfig>.Load(Path.Combine(ControllerConfigService.ConfigStoragePath, $"ScriptsConfig.cfg"));

        }

        public override Task StopService()
        {
            closing = true;

            return base.StopService();
        }

        public void PushAllScripts()
        {
            AllScriptsMsg msg = getAllScripts();
            msg.Publish(MessageType.ScriptMessage);
        }



        public void StartProcessing()
        {
            NetRequestReply.TrySubscribe(DirectMsgType.PrefabRequest, processRequest);

            GetExistingScripts(null);
            GetExistingShips();


            _scriptWatcher = new FileSystemWatcher(ScriptsFolder);
            _scriptWatcher.Changed += _watcher_Changed;
            _scriptWatcher.Renamed += _watcher_Renamed;
            _scriptWatcher.Created += _watcher_Created;
            _scriptWatcher.Deleted += _watcher_Deleted;
            


            _scriptWatcher.EnableRaisingEvents = true;

            _scriptWatcher.Error += _watcher_Error;

            Log.Info($"Starting file listener at {ScriptsFolder}");
        }

        /* Method handles all prefab requests */
        private async Task<bool> processRequest(Msg received)
        {
            if (!received.GetMessage(out RequestPrefabMessage msg))
                return false;

            if(string.IsNullOrEmpty(msg.PrefabName) || !TryLoadPrefab(msg.PrefabName, out byte[] compressed))
            {
                Log.Error("Prefab name is not defined, or failed to load the prefab");
                return false;
            }    
            msg.CompressedPrefabXML = compressed;

            Log.Info($"CompressedPrefab: {msg.CompressedPrefabXML == null}");
            Log.Info($"Received spawn from server {received.fromServer}! redirecting to target server {received.toServer}");
            received.UpdateMessageData(msg);
            return true;
        }

        private bool TryLoadPrefab(string prefabName, out byte[] prefabData)
        {
            if (shipPrefabs.TryGetValue(prefabName, out prefabData))
                return true;

            string filePath = Path.Combine(PrefabsFolder, prefabName + ".sbc");
            if (!File.Exists(filePath))
            {
                Log.Fatal($"Ship {prefabName} doesnt exist in the prefab folder!");
                return false;
            }


            //Add loaded grid into our memory dictionary so we dont have to keep reading files
            byte[] uncompressed = File.ReadAllBytes(filePath);
            prefabData = uncompressed.Compress();
            shipPrefabs.Add(prefabName, prefabData);
            Log.Warn($"Added {prefabName} - {prefabData.Length} bytes!");
            return true;
        }


        private void _watcher_Error(object sender, ErrorEventArgs e)
        {
            Log.Error(e);
        }

        public void GetExistingScripts(Action<string> FileFailed)
        {


            //This is dirty

            string[] allCSfiles = Directory.GetFiles(ScriptsFolder, "*.cs");
            string[] allTXTfiles = Directory.GetFiles(ScriptsFolder, "*.txt");
            List<string> allfiles = [.. allCSfiles, .. allTXTfiles];




            foreach (var file in allfiles)
            {
                if(!NexusScript.TryLoadScript(file, out NexusScript script))
                {
                    Log.Error($"Failed to load script {file}");
                    FileFailed?.Invoke(Path.GetFileName(file));
                    continue;
                }

                TryAddScriptToConfig(script);
            }


            for(int i = Configs.ConfiguredScripts.Count-1; i >= 0; i--)
            {
                NexusScript script = Configs.ConfiguredScripts[i];
                if (!allfiles.Any(x => Path.GetFileNameWithoutExtension(x) == script.ScriptName))
                {
                    Log.Warn($"Script {script.ScriptName} is missing from the file system!");
                    Configs.ConfiguredScripts.Remove(script);
                }
            }   




        }

        public void GetExistingShips()
        {
            prefabShips.Clear();
            string[] allPrefabs = Directory.GetFiles(PrefabsFolder, "*.sbc");
            foreach (var file in allPrefabs)
            {
                string name = Path.GetFileNameWithoutExtension(file);
                prefabShips.Add(name);
            }
         }



        private void TryAddScriptToConfig(NexusScript api)
        {

            NexusScript foundExisting = Configs.ConfiguredScripts.FirstOrDefault(x => x.Equals(api));

            if (foundExisting != null)
            {
                if (foundExisting.LastUpdated < api.LastUpdated)
                {
                    foundExisting.LastUpdated = api.LastUpdated;
                    foundExisting.ScriptData = api.ScriptData;
                }
            }
            else
            {
                Configs.ConfiguredScripts.Add(api);
                Configs.RefreshModel();
            }
        }





        public AllScriptsMsg getAllScripts()
        {

            AllScriptsMsg msg = new AllScriptsMsg();

            foreach(var script in Configs.ConfiguredScripts)
            {
                msg.compiledScripts.Add(script.getScriptMessage());
            }

            return msg;
        }




        private void _watcher_Deleted(object sender, FileSystemEventArgs e)
        {
            Log.Info($"File deleted: {e.FullPath} {e.ChangeType}");
        }

        private void _watcher_Renamed(object sender, RenamedEventArgs e)
        {
            Log.Info($"File renamed: {e.FullPath} {e.ChangeType}");
        }

        private void _watcher_Created(object sender, FileSystemEventArgs e)
        {
            Log.Info($"File created: {e.FullPath} {e.ChangeType}");
        }

        private void _watcher_Changed(object sender, FileSystemEventArgs e)
        {
            Log.Info($"File Changed: {e.FullPath} {e.ChangeType}");
        }
    }
}
