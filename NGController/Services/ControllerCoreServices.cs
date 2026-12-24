using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using NGController.SyncComponents;
using System.Net.Http;

namespace NGController.Services
{
    public static class ControllerCoreServices
    {
        /// <summary>
        /// Registers everything the controller needs apart from its UI. Shared by the WPF app and the headless host, which
        /// each add their own <see cref="IControllerPlatform"/>.
        /// </summary>
        public static IServiceCollection AddControllerCore(this IServiceCollection services)
        {
            services.AddHostedService<ApplicationHostService>();
            services.AddSingleton<HttpClient>();

            services.AddSingleton(DiscordService.getDiscordConfigs());
            services.AddSingleton<DiscordSocketClient>(); //Not mine

            /* CONTROLLER SERVICES: started in this order, stopped in reverse */

            services.AddControllerService<ControllerConfigService>();
            services.AddControllerService<ControllerSQLService>();
            services.AddControllerService<DiscordService>();
            services.AddControllerService<NexusService>();
            services.AddControllerService<ScriptService>();

            /* NEXUS SYNC SERVICES */

            services.AddSingleton<SyncGroupService>();
            services.AddControllerService<ChatSync>();
            services.AddControllerService<CommandSync>();
            services.AddControllerService<ConfigSync>();
            services.AddControllerService<OnlineServerSync>();
            services.AddControllerService<PlayerEvents>();
            services.AddControllerService<PlayerMetaData>();
            services.AddControllerService<PlayerTransportSync>();
            services.AddControllerService<SaveSync>();
            services.AddControllerService<SunRotationSync>();

            return services;
        }
    }
}
