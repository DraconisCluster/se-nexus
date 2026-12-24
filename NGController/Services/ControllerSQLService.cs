using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;
using NGController.Configs;
using NGController.SQL;
using NLog;
using NLog.Extensions.Logging;
using Npgsql;
using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using NGController.Logging;
using NGController.SQL.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Infrastructure;


namespace NGController.Services
{
    public class ControllerSQLService : ControllerServiceAPI
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();


        private string connectionString;
        private readonly BaseConfig configs;

        public bool IsConnected { get; private set; }



        public ControllerSQLService(ControllerConfigService configService) 
        {
            configs = configService.MainConfigs;
        }


        public override async Task<bool> StartService()
        {
           return await InitDatabase();
        }

        private string BuildConnectionString(string host, int port, string database, string username, string password)
        {
            return $"Host={host};Port={port};Database={database};Username={username};Password={password};Include Error Detail=true";
        }

        public async Task<bool> InitDatabase()
        {
            connectionString = BuildConnectionString(configs.SQLHost, configs.SQLPort, configs.SQLDatabase, configs.SQLUsername, configs.SQLPassword);
            try
            {
                using (SqlConnection sql = new SqlConnection(connectionString))
                {
                    IRelationalDatabaseCreator databaseCreator = sql.Database.GetService<IRelationalDatabaseCreator>();
                    if (!await databaseCreator.ExistsAsync())
                    {
                        Log.Info("Database does not exist, creating...");
                        await databaseCreator.CreateAsync();
                    }
                }

                using (ServiceProvider sp = GetMigratorService())
                {
                    IMigrationRunner runner = sp.GetRequiredService<IMigrationRunner>();
                    runner.LoadVersionInfoIfRequired();
                    runner.MigrateUp();
                    runner.ListMigrations();
                    runner.ValidateVersionOrder();
                }

                using (SqlConnection sql = new SqlConnection(connectionString))
                {
                    await sql.SaveChangesAsync();
                }

                Log.Info($"SQL postgres Service Started!", LogColor.DeepSkyBlue);
                IsConnected = true;
                return true;
            }
            catch (PostgresException ex)
            {
                if (ex.SqlState == "28P01")
                    Log.Error("SQL Authentication Error! Please verify username and password is correct!");
                else
                    Log.Fatal(ex);
            }
            catch (Npgsql.NpgsqlException ex)
            {
                if (ex.InnerException is SocketException)
                {
                    Log.Fatal("Failed to connect to the database. The target machine actively refused it. Verify credentials and ports are correct by using the test button in the config setup");
                }

                Log.Fatal(ex);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }
            IsConnected = false;
            return false;
        }

        private ServiceProvider GetMigratorService()
        {
            return new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddPostgres()
                    .WithGlobalConnectionString(connectionString)
                    .ScanIn(typeof(Migration_01).Assembly).For.Migrations())
                .AddLogging(x => x.AddNLog(LogManager.Configuration, new NLogProviderOptions()))
                .BuildServiceProvider(false);
        }

        public async Task<bool> ReloadDatabaseAsync()
        {
            try
            {
                return await InitDatabase();
            }
            catch(Exception ex)
            {
                Log.Fatal(ex);
                return false;
            }
        }



        public bool TryOpenConnection(out SqlConnection sql)
        {
            if (IsConnected)
            {
                sql = new SqlConnection(connectionString);
                return true;
            }
            sql = null;
            return false;
        }

        public SqlConnection OpenConnection()
        {
            if (!IsConnected)
                throw new InvalidOperationException("Unable to connect to the database, database init failed.");
            return new SqlConnection(connectionString);
        }



    }
}
