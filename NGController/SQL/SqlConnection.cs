using Microsoft.EntityFrameworkCore;
using NLog;
using NGController.SQL.Tables;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using FluentMigrator.Runner;
using NLog.Extensions.Logging;
using Discord;

namespace NGController.SQL
{

    public class SqlConnection : DbContext
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private readonly string connectionString;


        /* Hard Coded DBSets */
        public DbSet<IdentityTable> IdentityTables { get; set; }

        public DbSet<FactionDiscordTable> FactionDiscordTables { get; set; }

        /* Dynamic Types */

        public SqlConnection(string connectionString)
        {
            this.connectionString = connectionString;

            this.SaveChangesFailed += ControllerDB_SaveChangesFailed;
        }

        private void ControllerDB_SaveChangesFailed(object sender, SaveChangesFailedEventArgs e)
        {
            Log.Fatal(e.Exception, "Failed to save changes to Database");
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseNpgsql(connectionString);
        }

        public override void Dispose()
        {
            base.Dispose();
            this.SaveChangesFailed -= ControllerDB_SaveChangesFailed;
        }

        public void ClearAllData()
        {
            //Removes all data from dbset
            IdentityTables.RemoveRange(IdentityTables);
            Log.Warn("Cleared all data from tables!");
        }

        private ServiceProvider GetMigratorService()
        {
            return new ServiceCollection()
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddPostgres()
                    .WithGlobalConnectionString(connectionString)
                    .ScanIn(typeof(Migrations.Migration_01).Assembly).For.Migrations())
                .AddLogging(x => x.AddNLog(LogManager.Configuration, new NLogProviderOptions()))
                .BuildServiceProvider(false);
        }


        public Task<IdentityTable> GetIdentity(ulong discordID)
        {
            return IdentityTables.FirstOrDefaultAsync(x => x.DiscordID == discordID);
        }

        public async Task<IdentityTable> GetIdentityFromDiscordArg(string nameorid)
        {
            if (string.IsNullOrEmpty(nameorid))
                return null;

            if (ulong.TryParse(nameorid, out ulong steamid))
            {
                return await IdentityTables.FindAsync(steamid);
            }
            else
            {
                if (MentionUtils.TryParseUser(nameorid, out ulong discordID))
                    return await IdentityTables.FirstOrDefaultAsync(x => Equals(x.DiscordID, discordID));

                return await IdentityTables.FirstOrDefaultAsync(x => string.Equals(x.DisplayName, nameorid));
            }
        }

        public Task<FactionDiscordTable> GetFactionByFounder(ulong discordID)
        {
            return FactionDiscordTables.FirstOrDefaultAsync(x => x.FounderDiscordID == discordID);
        }

        public Task<FactionDiscordTable> GetFactionByID(long factionID)
        {
            return FactionDiscordTables.FirstOrDefaultAsync(x => x.FactionID == factionID);
        }

        public Task<FactionDiscordTable> GetFactionByChannel(ulong channel)
        {
            return FactionDiscordTables.FirstOrDefaultAsync(x => x.DiscordChannelID == channel);
        }

        public void RemoveFactionChat(FactionDiscordTable faction)
        {
            FactionDiscordTables.Remove(faction);

            Log.Info($"Removed faction {faction.FactionID} from SQL database...");
        }
    }
}
