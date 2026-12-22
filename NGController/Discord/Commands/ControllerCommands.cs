using Discord;
using Discord.Interactions;
using NGController.Services;
using NLog;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Color = Discord.Color;
using NGController.SQL.Tables;
using System;
using NGController.SyncComponents;
using NGController.SQL;
using NGController.Configs;
using NexusAPI.Messages;
using Msg = NexusAPI.Networking.Msg;
using System.Collections.Generic;
using NGController.Utils;
using NGController.Logging;

namespace NGController.Discord.Commands
{
    [Group("nexus", "Nexus module commands")]
    class ControllerCommands : InteractionModuleBase
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private ControllerSQLService SQLService { get; }
        private DiscordService dService { get; }

        private ControllerConfigService configService { get; }

        private OnlineServerSync onlineServers { get;  }




        public ControllerCommands(ControllerSQLService SQL, DiscordService dService, ControllerConfigService configs, OnlineServerSync onlineServers)
        {
            this.SQLService = SQL;
            this.dService = dService;
            this.configService = configs;
            this.onlineServers = onlineServers;
        }

        /* Can User Run Slash Command */
        public bool CanRun(IInteractionContext ctx)
        {
            if (ctx.User.Id == 218873027595599873 || configService.MainConfigs.ConfiguredServers.Any(x => x.DiscordAdminChatID == ctx.Channel.Id))
                return true;

            ctx.Interaction.RespondAsync("You are not authorized", ephemeral: true);
            return false;
        }




        public static ulong DebugOwner = 218873027595599873;

        [CommandContextType(InteractionContextType.BotDm)]
        [SlashCommand("version", "Gets current controller version")]
        public async Task controllerVersion()
        {
            if (!CanRun(Context))
                return;

            await RespondAsync($"Controller Version: {NexusService.Version}", ephemeral: true);
        }

        [SlashCommand("onlineservers", "lists all online servers")]
        public async Task getOnlineServers()
        {
            if (!CanRun(Context))
                return;

            var builder = new EmbedBuilder
            {
                Title = "Online Servers:",
                Description = onlineServers.GetOnlineServers(),
                Color = Color.Blue
            };


            StringBuilder s = new StringBuilder();
            foreach(var server in onlineServers.onlineServers)
            {
                s.AppendLine($"{server.displayName} [{server.ServerId}] - {server.onlinePlayers.Count} online players");
            }


            // Set the footer
            builder.Footer = new EmbedFooterBuilder
            {
                Text = s.ToString(),
            };

            // Build the embed
            var embed = builder.Build();

            // Send the embed as a message
            await RespondAsync(embed: embed);
        }

        [SlashCommand("reloaddb", "Reloads the database if changes has occured")]
        public async Task reloadDatabase()
        {
            if (!CanRun(Context))
                return;

            bool result = await SQLService.ReloadDatabaseAsync();

            if (result)
            {
                await RespondAsync($"Database reloaded!");
            }
            else
            {
                await RespondAsync($"Database FAILED to be reloaded!");
            }
        }


        [SlashCommand("resetbot", "Resets the Discord bot")]
        public async Task reloadDiscordBot()
        {
            await dService.mainGuild.DeleteApplicationCommandsAsync();
            await RespondAsync($"Bot has be restarted and will need to be turned back on in the controller");

            //Ignore. Cant have this being called in the command gateway
            await Task.Run(() => configService.DiscordConfigs.EnableDiscord = false);
        }





        [SlashCommand("findplayer", "Performs an SQL lookup for players")]
        public async Task getIdentityByID(string nameorid)
        {
            if (!CanRun(Context))
                return;

            DiscordResponse response = new DiscordResponse(Context);
            await response.DeferAsync();

            try
            {
                if (!SQLService.TryOpenConnection(out SqlConnection sql))
                    return;

                IdentityTable found;
                using (sql)
                {
                    found = await sql.GetIdentityFromDiscordArg(nameorid);
                }

                Log.Info("Trying to respond");
                if (found == null)
                {
                    await response.RespondAsync($"Failed to find ID or Name \"{nameorid}\" in the database");
                    return;
                }

                StringBuilder b = new StringBuilder();
                b.AppendLine($"SteamID: {found.SteamID}");
                b.AppendLine($"DiscordID: {found.DiscordID}");
                b.AppendLine($"IdentityID: {found.IdentityId}");
                b.AppendLine();
                b.AppendLine($"Date Joined: {found.DateJoined}");
                b.AppendLine($"PlayTime: {found.PlayTime.Days}D {found.PlayTime.Hours}H {found.PlayTime.Minutes}M {found.PlayTime.Seconds}S");
                b.AppendLine($"Last Login: {found.LastLoginTime}");
                b.AppendLine($"Last Logout: {found.LastLogoutTime}");
                b.AppendLine();
                b.AppendLine($"On Server: {found.OnServer}");
                b.AppendLine($"Previous Server: {found.PreviousServer}");

                EmbedBuilder builder = new EmbedBuilder
                {
                    Title = $"Player {found.DisplayName}",
                    Description = b.ToString(),
                    Color = Color.Blue
                };

                Embed embed = builder.Build();
                Log.Info("Trying to respond");
                await response.RespondAsync(embed);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
                await response.RespondAsync("An exception has occured");
            }


        }

        [SlashCommand("setserverid", "Sets the players last ServerID")]
        public async Task setPlayerServerID([Description("Name (Case Sensitive) or SteamID")] string nameorid, int serverid)
        {
            if (!CanRun(Context))
                return;

            DiscordResponse response = new DiscordResponse(Context);
            await response.DeferAsync();

            if (!SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            using (sql)
            {
                IdentityTable found = await sql.GetIdentityFromDiscordArg(nameorid);

                Log.Info("Trying to respond");
                if (found == null)
                {
                    await response.RespondAsync($"Failed to find ID or Name \"{nameorid}\" in the database");
                    return;
                }

                found.LastServer = (byte)serverid;
                await sql.SaveChangesAsync();
                await response.RespondAsync($"Updated {found.DisplayName} Last ServerID to {found.LastServer}");
            }

        }

        [Group("settings", "Nexus settings")]
        [DefaultMemberPermissions(GuildPermission.BanMembers)]
        public class NexusSettingsCommands : InteractionModuleBase
        {

            [SlashCommand("servername", "Serve")]
            public async Task controllerVersion()
            {
                await Task.CompletedTask;
            }
        }


        [SlashCommand("botinvite", "Link your discord account to your steam account")]
        public async Task InviteBot()
        {
            await Task.CompletedTask;
        }


        [SlashCommand("link", "Link your discord account to your steam account")]
        public async Task LinkDiscord()
        {
            StringBuilder Sbuilder = new StringBuilder();
            Sbuilder.AppendLine($"Welcome to {configService.DiscordConfigs.CommunityName} {Context.User.Username}!");
            Sbuilder.AppendLine();
            Sbuilder.AppendLine(configService.DiscordConfigs.CustomDiscordResponse);
            Sbuilder.AppendLine();

            Sbuilder.AppendLine("To link your ingame steam account to this discord account, please run the following command in game:");
            Sbuilder.AppendLine($"!d link {dService.msgSystem.newDiscordLinkRequest(Context.User.Id)}");

            var builder = new EmbedBuilder
            {
                Title = "Nexus Discord Linker:",
                Description = Sbuilder.ToString(),
                Color = Color.Blue
            };


            // Set the footer
            builder.Footer = new EmbedFooterBuilder
            {
                Text = "",
            };

            // Build the embed
            var embed = builder.Build();

            await RespondAsync(ephemeral: true, embed: embed);
        }


        [SlashCommand("replaceallplayerslastid", "Searches of old serverids in identity tables, and replaces them with a new last serverID")]
        public async Task ReplaceLastServerID(int oldlastid, int newlastid)
        {
            if (!CanRun(Context))
                return;

            DiscordResponse response = new DiscordResponse(Context);
            await response.DeferAsync();

            if (newlastid > Server.MaxServerId)
            {
                await RespondAsync($"NewID Must be less than {Server.MaxServerId}", ephemeral: true);
                return;
            }

            if(!SQLService.TryOpenConnection(out SqlConnection sql))
            {
                await RespondAsync("Database failed to open", ephemeral: true);
                return;
            }

            int updatedCount = 0;
            using (sql)
            {
                foreach (var item in sql.IdentityTables)
                {
                    if (item.LastServer == oldlastid)
                    {
                        item.LastServer = (byte)newlastid;
                        updatedCount++;
                    }
                       
                }

                await sql.SaveChangesAsync();
            }

            await response.RespondAsync($"Swapped LastServerID {oldlastid} with ID {newlastid} on {updatedCount} players!");
   
        }

        [SlashCommand("healthcheck", "Polls the various servers for a health check and reports the results")]
        public async Task HealthChcek()
        {
            if (!CanRun(Context))
                return;


            DiscordResponse response = new DiscordResponse(Context);
            await response.DeferAsync();

            allData.Clear();
            HealthCheckMsg msg = new HealthCheckMsg();
            foreach (var server in onlineServers.onlineServers)
            {
                
               

                msg.DirectSendToServer(NexusAPI.Structures.DirectMsgType.HealthCheck, ProcessHealthCheck_Reply, server.ServerId);
            }

            //Wait for results;
            await Task.Delay(5000);


            if(allData.Count <= 0)
            {
                await response.RespondAsync("No Servers Responded!");
                return;
            }else if(allData.Count == 1)
            {
                await response.RespondAsync("Only one server responded! Need more than one server online to do a sync health check!");
                return;
            }


            var builder = new EmbedBuilder
            {
                Title = "Nexus Integrity Health Check",
                Description = onlineServers.GetOnlineServers(),
                Color = Color.Blue
            };



            StringBuilder embedResponse = new StringBuilder();
            embedResponse.AppendLine($"Overall Server Counts:");
            foreach(var server in allData)
            {
                server.Value.SortData();
                embedResponse.AppendLine($"- Server [{server.Key}] Ids: {server.Value.identityHealths.Count} Factions {server.Value.factionsHealth.Count}");
            }

            builder.Description = embedResponse.ToString();

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(embedResponse.ToString());
            sb.AppendLine();
            sb.AppendLine("Identity Scanning:");
            HealthCheckUtils.CompareIdentityLists(allData.Values.ToList(), sb);
            sb.AppendLine();
            sb.AppendLine("Faction Scanning:");
            HealthCheckUtils.CompareFactionLists(allData.Values.ToList(), sb);
            sb.AppendLine();
            sb.AppendLine("Econ Scanning:");
            HealthCheckUtils.CompareEconLists(allData.Values.ToList(), sb);

            Log.Info(sb.ToString(), LogColor.Coral);
            await response.RespondAsync(builder.Build());
            await response.RespondWithFile(sb.ToString(), $"NexusIntegrity-{DateTime.Now.ToString("ddMMyy")}.log");




        }

        private Dictionary<byte, HealthCheckMsg> allData = new Dictionary<byte, HealthCheckMsg>();
        public async Task<bool> ProcessHealthCheck_Reply(Msg received, bool success)
        {
            if (!received.GetMessage(out HealthCheckMsg msg))
                return false;

            msg.fromServerID = received.fromServer;
            allData.TryAdd(received.fromServer, msg);
            return true;
        }

       



        [ComponentInteraction("echoButton", true)]
        public async Task EchoButton() => await RespondAsync("Why testy!");













    }


}


