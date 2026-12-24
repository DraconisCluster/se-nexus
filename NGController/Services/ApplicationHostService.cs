using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NGController.Utils;
#if !NEXUS_HEADLESS
using System.Windows;
using Wpf.Ui;
#endif

namespace NGController.Services
{
    /// <summary>
    /// Managed host of the application: starts the controller services and plugins, shows the main window,
    /// and stops the services on shutdown.
    /// </summary>
    public class ApplicationHostService : IHostedService
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IServiceProvider _serviceProvider;
        private IReadOnlyList<ControllerServiceAPI> _services = Array.Empty<ControllerServiceAPI>();
#if !NEXUS_HEADLESS
        private INavigationWindow _navigationWindow;
#endif

        public ApplicationHostService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Triggered when the application host is ready to start the service.
        /// </summary>
        /// <param name="cancellationToken">Indicates that the start process has been aborted.</param>
        public Task StartAsync(CancellationToken cancellationToken)
        {
            _serviceProvider.GetRequiredService<NexusService>().SetProtoClass(new LocalNetUtils());
            _serviceProvider.GetRequiredService<PluginAPI.PluginLoader>().StartAllPlugins(_serviceProvider);

            // Creates every controller service and plugin not created yet, in registration order: core services, then plugins.
            // A plugin that failed to load resolves to null and is skipped.
            _services = _serviceProvider.GetServices<ControllerServiceAPI>().Where(s => s != null).ToList();

            // Started in order but not awaited, so slow starts (Discord login, database setup) run side by side
            // and do not hold up the main window. Failures are logged instead of being lost.
            foreach (ControllerServiceAPI service in _services)
                _ = RunAndLogAsync(service, s => s.StartService(), "start");

#if !NEXUS_HEADLESS
            if (App.RunGUI && !Application.Current.Windows.OfType<Views.Windows.MainWindow>().Any())
            {
                _navigationWindow = _serviceProvider.GetRequiredService<INavigationWindow>();
                _navigationWindow.ShowWindow();
            }
#endif

            return Task.CompletedTask;
        }

        /// <summary>
        /// Triggered when the application host is performing a graceful shutdown.
        /// </summary>
        /// <param name="cancellationToken">Indicates that the shutdown process should no longer be graceful.</param>
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            // Every service is told to stop (in reverse order) before any is awaited, so one slow stop cannot
            // keep the others from running if the process exits.
            Task[] stops = _services.Reverse().Select(s => RunAndLogAsync(s, x => x.StopService(), "stop")).ToArray();
            try
            {
                await Task.WhenAll(stops).WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                Log.Warn("Shutdown timed out before all services stopped.");
            }
        }

        private static async Task RunAndLogAsync(ControllerServiceAPI service, Func<ControllerServiceAPI, Task> action, string what)
        {
            try
            {
                await action(service);
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"{service.GetType().Name} failed to {what}");
            }
        }
    }
}
