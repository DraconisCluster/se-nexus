using Microsoft.Extensions.DependencyInjection;
using NGController.Configs;
using NexusAPI.Networking;
using NexusAPI.Utilities;
using NLog;
using System;
using System.Reflection;
using System.Threading.Tasks;

namespace NGController.Services
{
    /* Main Nexus Service */
    public class NexusService : ControllerServiceAPI
    {
        public const byte thisID = 1;

        public static Version Version  => Assembly.GetExecutingAssembly().GetName().Version;
        private static Logger Log = LogManager.GetCurrentClassLogger();

        // Kept for external controller plugins. Inside the controller, take ControllerConfigService through the constructor.
        [Obsolete("Take ControllerConfigService through the constructor and use MainConfigs.")]
        public static BaseConfig Configs => ControllerConfigService.Current;

        private readonly BaseConfig _configs;
        private NetPoller msgPoller;
        private NetSubscriber msgSubscriber;
        private NetPublisher msgPublisher;
        private NetRequestReply msgDirect;

        private readonly ScriptService _ScriptService;
        private readonly IServiceProvider _serviceProvider;

        // SQL and Discord are parameters so they are created (and started) before this service.
        public NexusService(ControllerConfigService configService, ControllerSQLService DBService, DiscordService Dservice, ScriptService scripts, IServiceProvider serviceProvider)
        {
            _configs = configService.MainConfigs;
            _ScriptService = scripts;
            _serviceProvider = serviceProvider;
        }

        // Resolved here rather than in the constructor: NexusService is itself one of the controller services.
        private void StartNetworks()
        {
            // Includes controller plugins; one that failed to load resolves to null.
            foreach (ControllerServiceAPI service in _serviceProvider.GetServices<ControllerServiceAPI>())
            {
                if (service == null)
                    continue;

                try
                {
                    service.StartNetworking();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"{service.GetType().Name} failed to start networking");
                }
            }
        }


        public override Task StartService()
        {
            Log.Info("Initialized... Starting networking...");

            msgPoller = new NetPoller(_configs.SubSyncPort, _configs.PubSyncPort);
            msgPoller.Start();

            msgSubscriber = new NetSubscriber("127.0.0.1", _configs.SubSyncPort, thisID);
            msgPublisher = new NetPublisher("127.0.0.1", _configs.SubSyncPort, _configs.PubSyncPort, thisID);
            msgDirect = new NetRequestReply(msgSubscriber, msgPublisher, thisID);

            // Setup network encryption if enabled
            if (_configs.EnableNetworkEncryption)
            {
                NetSubscriber.SetEncryptionKey(_configs.NetworkEncryptionKey);
                msgPublisher.SetEncryptionKey(_configs.NetworkEncryptionKey);
                Log.Info("Network encryption initialized on controller");
            }

            try
            {
               _ScriptService.StartProcessing();
               StartNetworks();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex.ToString());
            }

            return Task.CompletedTask;
        }

        public override Task StopService()
        {
            msgPoller?.Dispose();
            msgSubscriber?.Dispose();
            msgPublisher?.Dispose();
            msgDirect?.Dispose();
            return Task.CompletedTask;
        }


        public void SetProtoClass(NexusProtoSerializer serializer)
        {
            NetUtils.setProtoClass(serializer);
        }
    }
}
