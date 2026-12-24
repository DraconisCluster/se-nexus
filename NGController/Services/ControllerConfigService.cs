using NGController.Configs;
using NexusAPI.Structures;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.ComponentModel;

namespace NGController.Services
{
    public class ControllerConfigService : ControllerServiceAPI
    {
        /* Main Controller Configs */
        public BaseConfig MainConfigs => _LocalAppConfigs?.Data;

        // The same config, for objects that cannot take constructor parameters: the XML-loaded Server, Cluster and Sector
        // configs, and static helpers. Everything else takes ControllerConfigService through its constructor.
        internal static BaseConfig Current { get; private set; }
        private SharedPersistent<BaseConfig> _LocalAppConfigs;
     
        /* Main Discord Configs */
        public BaseDiscordConfig DiscordConfigs => _DiscordAppConfigs?.Data;
        private SharedPersistent<BaseDiscordConfig> _DiscordAppConfigs;
        private readonly IControllerPlatform _platform;


        public static string ApplicationLocation => App.ApplicationLocation;
        public static string PlayerDataStoragePath { get { return Path.Combine(ApplicationLocation, "PlayerData"); } }
        public static string ConfigStoragePath { get { return Path.Combine(ApplicationLocation, "Configs"); } }
        public static string ScriptsFolder { get { return Path.Combine(ApplicationLocation, "Scripts"); } }



        public ControllerConfigService(IControllerPlatform platform)
        {
            Directory.CreateDirectory(PlayerDataStoragePath);
            Directory.CreateDirectory(ConfigStoragePath);
            Directory.CreateDirectory(ScriptsFolder);

            _platform = platform;
            _LocalAppConfigs = SharedPersistent<BaseConfig>.Load(Path.Combine(ConfigStoragePath, $"NexusControlConfig.cfg"));
            Current = MainConfigs;
            _DiscordAppConfigs = SharedPersistent<BaseDiscordConfig>.Load(Path.Combine(ConfigStoragePath, "DiscordConfig.cfg"));

            MainConfigs.PropertyChanged += MainConfigs_PropertyChanged;
        }

        private void MainConfigs_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (sender is IDataErrorInfo model)
            {
                string error = model[e.PropertyName];
                if (!string.IsNullOrEmpty(error))
                {
                    // Handle the validation error (e.g., display a message)
                    _platform.ShowError("Config Error", error);
                }
            }
        }
        public bool TryGetServerConfigs(byte ServerID, out ServerConfigGroup group)
        {
            group = null;
            Server ser = MainConfigs.ConfiguredServers.FirstOrDefault(x => x.ServerID == ServerID);
            if (ser == null)
                return false;

            group = MainConfigs.ConfiguredSettings.FirstOrDefault(x => x.ID == ser.SelectedConfigGroup);
            return group != null;
        }

        public bool TryGetServer(byte serverID, out Server server)
        {
            server = MainConfigs.ConfiguredServers.FirstOrDefault(x => x.ServerID == serverID);
            return server != null;
        }


        public override Task StartService()
        {
            return base.StartService();
        }

    }
}
