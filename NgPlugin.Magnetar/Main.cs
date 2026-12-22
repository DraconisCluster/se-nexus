using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using NexusAPI.ConfigAPI;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.Commands.Magnetar;
using NGPlugin.Config;
using NGPlugin.SyncComponents.Chat;
using NGPlugin.SyncComponents.Servers;
using NGPlugin.Utilities;
using NLog;
using PluginSdk;
using PluginSdk.Commands;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using Torch.API;
using Torch.Managers.ChatManager;
using Torch.Managers.PatchManager;
using Torch.Server;
using Torch.Session;
using VRage.FileSystem;
using VRage.Game;
using VRage.Plugins;

namespace NGPlugin
{
    /// <summary>
    /// Entry point on Magnetar, in place of NGPlugin/Main.cs. Magnetar initializes plugins before it loads the world,
    /// so the controller's config is requested, and the game patched, directly in <see cref="Init"/>.
    /// </summary>
    public class Main : IPlugin
    {
        private static readonly Logger Log = LogManager.GetLogger("Nexus");
        public static bool isServerStopped = false;
        public static Version PluginVersion { get; private set; }

        //Configs
        public static Configs Config => _config?.Data;
        public static SharedPersistent<Configs> _config;
        public static string PluginStorageDir { get; private set; }

        /// <summary>Found by Magnetar, to show the settings in Quasar.</summary>
        public PluginSettings PluginConfig { get; } = new PluginSettings();

        //Networking
        public static NetRequestReply reqReply;
        public static NetSubscriber msgSubscriber;
        public static NetPublisher msgPublisher;

        public static TorchServer ServerInstance { get; set; }
        public static TorchSession ServerSession { get; set; }

        private bool sessionLoaded;
        private int stopped;

        public void Init(object gameInstance)
        {
            MagnetarLogTarget.Install();

            Version version = typeof(Main).Assembly.GetName().Version;
            PluginVersion = new Version(version.Major, version.Minor, version.Build);
            NetUtils.setProtoClass(new LocalNetUtils());

            ServerInstance = new TorchServer();

            // The instance folder, where Torch keeps the file too
            PluginStorageDir = MyFileSystem.UserDataPath;
            LoadConfigs();
            Log.Info($"Nexus Global v{PluginVersion} Initialized!");

            StartNetworking();
            LoadScriptReferences();
            SyncBase.GetAllSyncClasses(typeof(Main).Assembly, Config.ServerID, AddSharedServices);

            Log.Info($"AppVersion: {MyFinalBuildConstants.APP_VERSION} ProductName: {MyGameService.Networking.ProductName}");

            // Waits until the controller answers. The world must not load without its config.
            ControllerConfig.RequestConfigs();
            PatchGame();

            ServerCommands.Register(typeof(Main).Assembly, CommandRoots.All);

            MySession.OnLoading += OnSessionLoading;
            MySession.AfterLoading += OnSessionLoaded;
            MySession.OnUnloading += OnSessionUnloading;
            MySession.OnUnloaded += Stop;
            ServerControl.Terminating += OnTerminating;
        }

        private void LoadConfigs()
        {
            _config = SharedPersistent<Configs>.Load(Path.Combine(PluginStorageDir, "NexusSync.cfg"));
            PluginConfig.Bind(Config);

            if (Config.WipeGridsInIncorrectSectorsOnStartup)
                Log.Info("YOU ARE WIPING ALL GRIDS ON SERVER STARTUP THAT ARE NOT IN THE CORRECT SECTOR!");
        }

        private static void StartNetworking()
        {
            try
            {
                msgSubscriber = new NetSubscriber(Config.ControllerIP, Config.SubscriberPort, Config.ServerID);
                msgPublisher = new NetPublisher(Config.ControllerIP, Config.SubscriberPort, Config.PublisherPort, Config.ServerID);
                reqReply = new NetRequestReply(msgSubscriber, msgPublisher, Config.ServerID);

                if (Config.EnableNetworkEncryption)
                {
                    NetSubscriber.SetEncryptionKey(Config.NetworkEncryptionKey);
                    msgPublisher.SetEncryptionKey(Config.NetworkEncryptionKey);
                    Log.Info("Network encryption initialized on plugin");
                }

                reqReply.SetDebug(Config.debugMode);
                msgPublisher.SetDebug(Config.debugMode);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }
        }

        /// <summary>
        /// Plugin-wide objects that sync components can take as constructor parameters.
        /// </summary>
        private static void AddSharedServices(IServiceCollection services)
        {
            services.AddSingleton(ServerInstance);
            services.AddSingleton(Config);

            // Registered as existing instances, so the container never disposes them; Stop does.
            if (msgSubscriber != null) services.AddSingleton(msgSubscriber);
            if (msgPublisher != null) services.AddSingleton(msgPublisher);
            if (reqReply != null) services.AddSingleton(reqReply);
        }

        /// <summary>
        /// Controller scripts are compiled against the loaded assemblies. .NET 10 loads its many small assemblies on
        /// first use, so load all of them before ScriptCompiler takes the list.
        /// </summary>
        private static void LoadScriptReferences()
        {
#if NETCOREAPP
            string runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
            foreach (string file in Directory.EnumerateFiles(runtimeDir, "*.dll"))
            {
                try
                {
                    Assembly.Load(AssemblyName.GetAssemblyName(file));
                }
                catch (Exception ex) when (ex is BadImageFormatException || ex is IOException)
                {
                    // Native library
                }
            }
#endif
        }

        private static void PatchGame()
        {
            bool success;
            try
            {
                WorldSettings.Patch(PatchManager.Harmony);
                success = SyncBase.PatchAll(new PatchManager());
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
                success = false;
            }

            if (!success)
            {
                // As on Torch. Loading the world would let it run, and save, without the rest of the cluster.
                Log.Fatal("Patching Failed. Nexus Not Ready! Please Restart Server!");
                Thread.Sleep(Timeout.Infinite);
            }

            Log.Info("Patching Complete. Nexus Ready");
        }

        private void OnSessionLoading()
        {
            Log.Info("Server Starting loading!");
            isServerStopped = false;
            ServerInstance.GameState = TorchGameState.Loading;

            ServerSession = new TorchSession();
            ServerSession.Managers.Add(new ChatManagerServer());

            SyncBase.InitializeAll();
        }

        private void OnSessionLoaded()
        {
            isServerStopped = false;
            sessionLoaded = true;
            ServerInstance.GameState = TorchGameState.Loaded;
            ServerInstance.State = ServerState.Running;
            ServerSession.Managers.GetManager<ChatManagerServer>().Attach(MyMultiplayer.Static);

            // Synced servers call this from FactionSync's patch
            if (RegionHandler.ThisServer.SectorType == ServerType.NonSyncedNonSectored)
                SyncBase.StartAll();

            SyncBase.LoadedAll();
            CommandSync.RequestCommands();
        }

        private void OnSessionUnloading()
        {
            ServerInstance.GameState = TorchGameState.Unloading;
        }

        private byte frame60;
        private byte frame15;

        public void Update()
        {
            DeleteIdentityCharacters();

            if (frame60 >= 60)
            {
                SyncBase.UpdateAll60();
                frame60 = 0;
            }
            else
            {
                frame60++;
            }

            if (frame15 >= 15)
            {
                SyncBase.UpdateAll15();
                frame15 = 0;
            }
            else
            {
                frame15++;
            }
        }

        private static void DeleteIdentityCharacters()
        {
            if (MyEntities.GetEntities() == null)
                return;

            foreach (MyCharacter character in MyEntities.GetEntities().OfType<MyCharacter>().ToList())
            {
                if (character.GetIdentity() == null)
                {
                    Log.Fatal($"Character {character.Name} doesnt have identity");
                    character.Close();
                    character.Delete();
                }
            }
        }

        /// <summary>
        /// Magnetar ends the process without the Game.Exit call that OnlineServerSync patches, so send the players to
        /// the lobby from here. This runs before the world is saved.
        /// </summary>
        private void OnTerminating(ServerTerminationKind kind) => SendPlayersToLobby();

        private void SendPlayersToLobby()
        {
            if (!sessionLoaded)
                return;

            sessionLoaded = false;

            try
            {
                GameThread.RunBlocking(() =>
                {
                    OnlineServerSync.OnGameExit();
                    // No more updates may follow to send them
                    MyNetworkWriter.SendAll();
                }, TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to send players to the lobby");
            }
        }

        /// <summary>
        /// Called by Magnetar when the server stops, after the last save. The session is still loaded then.
        /// </summary>
        public void Dispose()
        {
            // Not done yet if the server was stopped by a signal, which does not raise Terminating
            SendPlayersToLobby();
            Stop();
        }

        private void Stop()
        {
            if (ServerInstance == null || Interlocked.Exchange(ref stopped, 1) != 0)
                return;

            Log.Info("Server is Unloading... Stopping Services...");
            isServerStopped = true;
            sessionLoaded = false;
            ServerInstance.GameState = TorchGameState.Unloaded;
            ServerInstance.State = ServerState.Stopped;
            ServerSession?.Managers.GetManager<ChatManagerServer>().Detach();
            SyncBase.StopAll();

            Log.Info("Services Stopped. Unloading Networking...");
            reqReply?.Dispose();
            msgSubscriber?.Dispose();
            msgPublisher?.Dispose();
            Log.Info("Fully unloaded the server (This is not an error)!");
        }
    }
}
