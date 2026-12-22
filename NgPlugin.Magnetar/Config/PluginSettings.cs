using System.ComponentModel;
using PluginSdk.Config;

namespace NGPlugin.Config
{
    /// <summary>
    /// The options of the Torch plugin's settings page, for Quasar. They are stored in NexusSync.cfg like on Torch.
    /// Changes apply after a restart, except debug mode.
    /// </summary>
    public class PluginSettings : PluginConfig
    {
        [StringOption(description: "IP address of the Nexus controller")]
        public string ControllerIP { get; set => SetField(ref field, value); } = new Configs().ControllerIP;

        [IntOption(1, ushort.MaxValue, "Publisher port of the controller")]
        public int PublisherPort { get; set => SetField(ref field, value); } = new Configs().PublisherPort;

        [IntOption(1, ushort.MaxValue, "Subscriber port of the controller")]
        public int SubscriberPort { get; set => SetField(ref field, value); } = new Configs().SubscriberPort;

        [IntOption(2, byte.MaxValue, "ID of this server, as set in the controller")]
        public int ServerID { get; set => SetField(ref field, value); } = new Configs().ServerID;

        [BoolOption("Debug mode: log more details")]
        public bool DebugMode { get; set => SetField(ref field, value); } = new Configs().debugMode;

        [BoolOption("Encrypt network traffic. Must match the controller")]
        public bool EnableNetworkEncryption { get; set => SetField(ref field, value); } = new Configs().EnableNetworkEncryption;

        [StringOption(description: "Network encryption key. Must match the controller")]
        public string NetworkEncryptionKey { get; set => SetField(ref field, value); } = new Configs().NetworkEncryptionKey;

        /// <summary>Copies the values from the config and writes later changes back to it, which saves it.</summary>
        internal void Bind(Configs config)
        {
            ControllerIP = config.ControllerIP;
            PublisherPort = config.PublisherPort;
            SubscriberPort = config.SubscriberPort;
            ServerID = config.ServerID;
            DebugMode = config.debugMode;
            EnableNetworkEncryption = config.EnableNetworkEncryption;
            NetworkEncryptionKey = config.NetworkEncryptionKey;

            PropertyChanged += (sender, e) => Write(config, e);
        }

        private void Write(Configs config, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(ControllerIP): config.ControllerIP = ControllerIP; break;
                case nameof(PublisherPort): config.PublisherPort = (ushort)PublisherPort; break;
                case nameof(SubscriberPort): config.SubscriberPort = (ushort)SubscriberPort; break;
                case nameof(ServerID): config.ServerID = (byte)ServerID; break;
                case nameof(DebugMode): config.debugMode = DebugMode; break;
                case nameof(EnableNetworkEncryption): config.EnableNetworkEncryption = EnableNetworkEncryption; break;
                case nameof(NetworkEncryptionKey): config.NetworkEncryptionKey = NetworkEncryptionKey; break;
            }
        }
    }
}
