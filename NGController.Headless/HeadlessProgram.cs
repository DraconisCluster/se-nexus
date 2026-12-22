using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NGController.Configs;
using NGController.PluginAPI;
using NGController.Services;
using NLog;
using NLog.Extensions.Logging;
using System;
using System.IO;
using System.Threading.Tasks;

namespace NGController
{
    public static class HeadlessProgram
    {
        public static async Task<int> Main(string[] args)
        {
            FileStream instanceLock;
            try
            {
                Directory.CreateDirectory(App.ApplicationLocation);
                // Held until the process ends. Two controllers on one data folder would overwrite each other's saves.
                instanceLock = new FileStream(Path.Combine(App.ApplicationLocation, "controller.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Cannot use data folder {App.ApplicationLocation}. Either another controller is using it, or this user cannot write to it. {ex.Message}");
                return 1;
            }

            using (instanceLock)
            {
                GlobalDiagnosticsContext.Set("dataDir", App.ApplicationLocation);
                Logger log = LogManager.GetLogger("NGController");
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    log.Fatal(e.ExceptionObject as Exception, "Unhandled exception");
                    LogManager.Flush();
                };

                try
                {
                    log.Info($"Starting headless Nexus controller {NexusService.Version}. Data folder: {App.ApplicationLocation}");

                    using IHost host = Host.CreateDefaultBuilder(args)
                        .UseContentRoot(AppContext.BaseDirectory)
                        .ConfigureLogging(logging => logging.ClearProviders().AddNLog())
                        .ConfigureServices(LoadServices)
                        .Build();

                    ApplyEnvironment(host.Services.GetRequiredService<ControllerConfigService>().MainConfigs);

                    // Ctrl+C and SIGTERM (docker stop, systemctl stop) stop the services before this returns
                    await host.RunAsync();
                    return 0;
                }
                catch (Exception ex)
                {
                    log.Fatal(ex, "The controller stopped because of an error");
                    return 1;
                }
                finally
                {
                    LogManager.Shutdown();
                }
            }
        }

        private static void LoadServices(IServiceCollection services)
        {
            services.AddControllerCore();
            services.AddSingleton<IControllerPlatform, HeadlessPlatform>();
            services.AddHostedService<DatabaseReconnectService>();

            // Registered last, so plugins start after the controller services and stop before them
            PluginLoader plugins = new PluginLoader(Path.Combine(App.ApplicationLocation, "Plugins"));
            services.AddSingleton(plugins);
            plugins.LoadAllPlugins(services);
        }

        /// <summary>Database settings from the environment replace the ones in the config file, and are saved to it.</summary>
        private static void ApplyEnvironment(BaseConfig config)
        {
            config.SQLHost = Read("NEXUS_SQL_HOST") ?? config.SQLHost;
            config.SQLDatabase = Read("NEXUS_SQL_DATABASE") ?? config.SQLDatabase;
            config.SQLUsername = Read("NEXUS_SQL_USERNAME") ?? config.SQLUsername;
            config.SQLPassword = Read("NEXUS_SQL_PASSWORD") ?? config.SQLPassword;

            string port = Read("NEXUS_SQL_PORT");
            if (port != null)
                config.SQLPort = int.TryParse(port, out int number) ? number : throw new InvalidOperationException($"NEXUS_SQL_PORT is not a number: {port}");
        }

        private static string Read(string variable)
        {
            string value = Environment.GetEnvironmentVariable(variable);
            return string.IsNullOrEmpty(value) ? null : value;
        }
    }
}
