using Microsoft.Extensions.Hosting;
using NGController.Services;
using NLog;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace NGController
{
    /// <summary>
    /// ControllerSQLService tries to connect once at startup. In the WPF app the user can retry from the settings page; here
    /// nobody can, and the database may start after the controller (a host reboot, for example), so keep trying.
    /// </summary>
    public class DatabaseReconnectService : BackgroundService
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        // Longer than Npgsql's 15 second connect timeout, so the first try has finished before this one starts.
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

        private readonly ControllerSQLService _database;

        public DatabaseReconnectService(ControllerSQLService database)
        {
            _database = database;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(RetryDelay, stoppingToken);

            while (!_database.IsConnected)
            {
                Log.Warn("No database connection. Trying again...");
                if (await _database.ReloadDatabaseAsync())
                    return;

                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }
}
