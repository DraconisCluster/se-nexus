using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Torch;
using Torch.API;
using Torch.API.Session;
using Torch.API.Managers;
using Torch.Managers.PatchManager;
using Torch.API.Plugins;
using System.Windows.Controls;
using NGPlugin.UI;
using NexusAPI.Networking;
using NLog;
using Torch.Session;
using NGPlugin.Config;
using Torch.Server;
using System.IO;
using System.Reflection;
using NexusAPI.Utilities;
using NGPlugin.Utilities;
using NexusAPI.Structures;
using NGPlugin.GameFixes;
using System.Windows.Media;
using System.Text.RegularExpressions;
using System.Threading;
using VRage.Game;
using Sandbox.Engine.Networking;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using System.Linq;
using NGPlugin.BoundarySystem;
using NGPlugin.SyncComponents.Chat;

namespace NGPlugin
{
    public class Main : TorchPluginBase, IWpfPlugin
    {
        private static readonly Logger Log = LogManager.GetLogger("Nexus");
        public static Version MinControllerVer = new Version("2.5.05");
        public static bool isServerStopped = false;
        public static Version PluginVersion { get; private set; }


        //Configs
        public static Configs Config => _config?.Data;
        public static SharedPersistent<Configs> _config;
        public static string PluginStorageDir { get; private set; }


        //UI
        public static UserControlInterface wpfControl;
        public UserControl GetControl() => wpfControl ?? (wpfControl = new UserControlInterface());


        //Networking
        public static NetRequestReply reqReply;
        public static NetSubscriber msgSubscriber;
        public static NetPublisher msgPublisher;


        public static TorchServer ServerInstance { get; set; }
        public static TorchSession ServerSession { get; set; }


        public override void Init(ITorchBase torch)
        {
            /*  Initial entry for torch plugin
             * 
             */


           
            PluginVersion = System.Version.Parse(Regex.Replace(this.Version, "[A-Za-z -]", ""));
            LocalNetUtils serializer = new LocalNetUtils();
            NetUtils.setProtoClass(serializer);

            ServerInstance = (TorchServer)torch;
            PatchStart();


            ServerInstance.DedicatedInstance.InstanceLoaded += DedicatedInstance_InstanceLoaded;

            PluginStorageDir = StoragePath;

            TorchSessionManager TorchSession = Torch.Managers.GetManager<TorchSessionManager>();
            if (TorchSession != null)
                TorchSession.SessionStateChanged += TorchSession_SessionStateChanged;


            loadConfigs();
            Log.Info($"Nexus Global {this.Version} Initialized!", Brushes.DarkOrange);
           
            StartNetworking();

            SyncBase.GetAllSyncClasses(Assembly.GetExecutingAssembly(), Config.ServerID, AddSharedServices);

        }

        /// <summary>
        /// Plugin-wide objects that sync components can take as constructor parameters.
        /// </summary>
        private void AddSharedServices(IServiceCollection services)
        {
            services.AddSingleton<ITorchBase>(ServerInstance);
            services.AddSingleton(ServerInstance);

            // Loaded once in Init, before the sync components are created.
            services.AddSingleton(Config);

            // Registered as existing instances, so the container never disposes them; UnloadComponents does.
            if (msgSubscriber != null) services.AddSingleton(msgSubscriber);
            if (msgPublisher != null) services.AddSingleton(msgPublisher);
            if (reqReply != null) services.AddSingleton(reqReply);
        }

        private void PatchLogging(PatchManager manager)
        {
            TorchFlowDocument doc = new TorchFlowDocument();
            doc.Patch(manager);
            PatchContext ctx = manager.AcquireContext();
            SyncBase.tryPatchClass(doc.GetType(), ctx);
        }


        private static bool CanRun = false;
        private void DedicatedInstance_InstanceLoaded(Torch.Server.ViewModels.ConfigDedicatedViewModel obj)
        {
            Log.Info("Starting Nexus plugin");
            Log.Info($"AppVersion: {MyFinalBuildConstants.APP_VERSION.ToString()} ProductName: {MyGameService.Networking.ProductName}", Brushes.DarkOrange);
            CanRun = ControllerConfig.RequestConfigs();

            PatchManager manager = Torch.Managers.GetManager<PatchManager>();
            if (manager != null && CanRun)
            {
                if (!SyncBase.PatchAll(manager))
                {
                    Log.Fatal("Patching Failed. Nexus Not Ready! Please Restart Server!");
                    Thread.Sleep(Timeout.Infinite);
                }

                PatchManager.CommitInternal();
                Log.Info("Patching Complete. Nexus Ready", Brushes.SpringGreen);
            }
        }


        #region HoldStart
        private void PatchStart()
        {
            //Use torch patcher for this crap
            PatchManager _pm = ServerInstance.Managers.GetManager<PatchManager>();
            PatchLogging(_pm);

            PatchContext _context = _pm.AcquireContext();

            MethodInfo TorchStart = typeof(VRageGame).GetMethod("SignalStart", BindingFlags.Instance | BindingFlags.Public);
            MethodInfo Target = typeof(Main).GetMethod(nameof(WaitTillCanRun), BindingFlags.NonPublic | BindingFlags.Static);

            _context.GetPattern(TorchStart).Prefixes.Add(Target);
        }

        private static void WaitTillCanRun()
        {
            while (!CanRun) 
            {
                Task.Delay(100);
            }
        }

        #endregion

        private void StartNetworking()
        {
            try
            {

                msgSubscriber = new NetSubscriber(Config.ControllerIP, Config.SubscriberPort, Config.ServerID);
                msgPublisher = new NetPublisher(Config.ControllerIP, Config.SubscriberPort, Config.PublisherPort, Config.ServerID);
                reqReply = new NetRequestReply(msgSubscriber, msgPublisher, Config.ServerID);

                // Setup network encryption if enabled
                if (Config.EnableNetworkEncryption)
                {
                    NetSubscriber.SetEncryptionKey(Config.NetworkEncryptionKey);
                    msgPublisher.SetEncryptionKey(Config.NetworkEncryptionKey);
                    Log.Info("Network encryption initialized on plugin", Brushes.LimeGreen);
                }

                reqReply.SetDebug(Config.debugMode);
                msgPublisher.SetDebug(Config.debugMode);
            }
            catch(Exception ex)
            {

                Log.Fatal(ex);
            }
        }



        private void loadConfigs()
        {
            string path = Path.Combine(PluginStorageDir, "NexusSync.cfg");
            _config = SharedPersistent<Configs>.Load(path);

            if (Config.WipeGridsInIncorrectSectorsOnStartup)
            {
                Log.Info("YOU ARE WIPING ALL GRIDS ON SERVER STARTUP THAT ARE NOT IN THE CORRECT SECTOR!", Brushes.Yellow);
            }
        }



        private void TorchSession_SessionStateChanged(ITorchSession session, TorchSessionState newState)
        {
            Log.Info($"Session Changed: {newState}", Brushes.Coral);
            ServerSession = (TorchSession)session;


            switch (newState)
            {
                case TorchSessionState.Loading:
                    isServerStopped = false;
                    Log.Info("Server Starting loading!", Brushes.SpringGreen);
                    SyncBase.InitializeAll();
                    break;

                case TorchSessionState.Loaded:
                    isServerStopped = false;
                    
                    //Start all is only called in faction patch to fix npc factions getting created (Maybe not fixed) But if server is non synced start all not patched so we call it here
                    if(RegionHandler.ThisServer.SectorType == NexusAPI.ConfigAPI.ServerType.NonSyncedNonSectored)
                        SyncBase.StartAll();

                    SyncBase.LoadedAll();
                    CommandSync.RequestCommands();
                    break;

                case TorchSessionState.Unloading:
                    isServerStopped = false;
                    break;

                case TorchSessionState.Unloaded:
                    Log.Info("Server is Unloading... Stopping Services...", Brushes.Coral);
                    isServerStopped = true;
                    SyncBase.StopAll();
                    Log.Info("Services Stopped. Unloading Networking...", Brushes.Coral);
                    UnloadComponents();
                    Log.Info("Fully unloaded the server (This is not an error)!", Brushes.SpringGreen);
                    break;

                default:
                    
                    break;
            }

        }


        byte Frame60 = 0;
        byte Frame15 = 0;
        public override void Update()
        {

            DeleteIdentityCharacters();
            if (Frame60 >= 60)
            {
                SyncBase.UpdateAll60();
                Frame60 = 0;
            }
            else
            {
                Frame60++;
            }


            if(Frame15 >= 15)
            {
                SyncBase.UpdateAll15();
                Frame15 = 0;
            }
            else
            {
                Frame15++;
            }
        }

        public void DeleteIdentityCharacters()
        {
            if(MyEntities.GetEntities() == null)
            {
                return;
            }

            var characters = MyEntities.GetEntities().OfType<MyCharacter>().ToList();
            foreach (var character in characters)
            {
                if(character.GetIdentity() == null)
                {
                    Log.Fatal($"Character {character.Name} doesnt have identity");
                    character.Close();
                    character.Delete();
                }
            }
        }

        public void UnloadComponents()
        {
            reqReply?.Dispose();
            msgSubscriber?.Dispose();
            msgPublisher?.Dispose();
        }
    }
}
