using Discord;
using Discord.Interactions;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NGController.Configs;
using NGController.Services;
using NGController.SQL;
using NGController.SQL.Tables;
using NGController.SyncComponents;
using NLog;
using System.Text;
using System.Threading.Tasks;

namespace NGController.Discord.Commands
{
    [Group("faction", "Nexus Faction Bridge commands")]
    class FactionBridgeCommands : InteractionModuleBase
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private ControllerSQLService SQLService { get; }
        private DiscordService dService { get; }
        private ControllerConfigService configService { get; }
        private OnlineServerSync onlineServers { get; }




        public FactionBridgeCommands(ControllerSQLService SQL, DiscordService dService, ControllerConfigService configs, OnlineServerSync onlineServers)
        {
            this.onlineServers = onlineServers;
            this.SQLService = SQL;
            this.dService = dService;
            this.configService = configs;
        }

        public async Task<bool> CanRunAsync(IInteractionContext context)
        {
            if (context == null || !SQLService.TryOpenConnection(out SqlConnection sql))
                return false;

            using (sql)
            {
                IdentityTable id = await sql.GetIdentity(Context.Interaction.User.Id);
                if (id == null)
                {
                    await RespondAsync("You have not registered your discord account yet! Please run the **/nexus link** command!", ephemeral: true);
                    return false;
                }

                return true;
            }
        }


        [SlashCommand("help", "Gets all faction commands and their descriptions")]
        public async Task Help()
        {
            string Link = @"https://discord.com/oauth2/authorize?client_id=" + Context.Client.CurrentUser.Id + "&scope=bot";

            StringBuilder Sbuilder = new StringBuilder();
            Sbuilder.AppendLine($"Hey {Context.User.Username}!");

            if(!string.IsNullOrEmpty(configService.DiscordConfigs.CustomFactionLinkResponse))
                Sbuilder.AppendLine(configService.DiscordConfigs.CustomFactionLinkResponse);

            Sbuilder.AppendLine();
            Sbuilder.AppendLine($"To use the Nexus Faction Bridge, register your Discord account with **/nexus link** and be the Ingame Faction Owner. You can also invite the bot to your personal Discord using the link below:");
            Sbuilder.AppendLine();
            Sbuilder.AppendLine($"BotInvite: {Link}");
            Sbuilder.AppendLine();
            Sbuilder.AppendLine("Below is a list of commands to get you started:");
            Sbuilder.AppendLine("**/faction chatlink** - Binds the channel the command is ran in to your factions chat");
            Sbuilder.AppendLine("**/faction listmembers** - Lists the members of your faction and pending applicants");
            Sbuilder.AppendLine("**/faction promote** - Promotes a player in the faction to leader");
            Sbuilder.AppendLine("**/faction demote** - Demotes a faction leader to member");
            Sbuilder.AppendLine("**/faction kick** - Removes a player from the faction");
            Sbuilder.AppendLine("**/faction chatunlink** - Unbinds the faction's chat from discord");
            Sbuilder.AppendLine("");
            Sbuilder.AppendLine("Permissions for these commands match the ingame permissions. Linking is **ONLY FOR SYNCED SERVERS**");


            var builder = new EmbedBuilder
            {
                Title = "Nexus Faction Bridge",
                Description = Sbuilder.ToString(),
                Color = Color.Orange
            };


            builder.Footer = new EmbedFooterBuilder
            {
                Text = "- WARNING: THIS BOT IS HOSTED BY YOUR SERVER COMMUNITY. MAKE SURE YOU SET THE PERMISSIONS ACCORDINGLY. -",
            };

            var embed = builder.Build();

            await RespondAsync(ephemeral: false, embed: embed);
        }

        [SlashCommand("chatlink", "Binds the channel the command is ran in to your factions chat")]
        public async Task ChatLink()
        {
            if (!configService.DiscordConfigs.EnableFactionDiscord)
            {
                await RespondAsync("This feature is not enabled");
                return;
            }

            if (!await CanRunAsync(Context) || !SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            using (sql)
            {

                //Check to see if this user already registered a discord
                FactionDiscordTable faction = await sql.GetFactionByFounder(Context.Interaction.User.Id);
                if (faction != null)
                {
                    await RespondAsync($"You have already registered [{faction.Tag}] - {faction.Name}!");
                    return;
                }

                faction = await sql.GetFactionByChannel(Context.Interaction.ChannelId.Value);
                if (faction != null)
                {
                    await RespondAsync($"This channel has already been lined to [{faction.Tag}] - {faction.Name}!");
                    return;
                }

                //defer async
                DiscordResponse response = new DiscordResponse(Context);
                await response.DeferAsync();

                //Get an online server

                if (!onlineServers.TryGetFirstSyncedServer(out Server server))
                {
                    await response.RespondAsync("There are no synced servers online! Please try again later!");
                    return;
                }

                IdentityTable id = await sql.GetIdentity(Context.Interaction.User.Id);
                FactionDiscordMessage msg = new FactionDiscordMessage(FactionDiscordMessage.MessageType.ChatLinkRequest);
                msg.SteamID = id.SteamID;

                msg = await msg.DirectSendToServer<FactionDiscordMessage>(DirectMsgType.DiscordFactionLink, ProcessReply, server.Serializable);

                if (msg == null)
                {
                    await response.RespondAsync($"{server.Name} did not respond. Please try again later!");
                    return;
                }


                if (msg.Success)
                {
                    faction = await sql.GetFactionByID(msg.FactionID);
                    if (faction != null)
                    {
                        await response.RespondAsync($"This faction [{faction.Tag}] - {faction.Name} has already been linked!");
                        return;
                    }

                    FactionDiscordTable factiontable = new FactionDiscordTable();
                    factiontable.DiscordChannelID = Context.Channel.Id;
                    factiontable.DiscordGuildID = Context.Guild.Id;
                    factiontable.FounderDiscordID = Context.User.Id;
                    factiontable.Name = msg.FactionName;
                    factiontable.FactionID = msg.FactionID;
                    factiontable.Tag = msg.FactionTag;
                    factiontable.FounderID = msg.SteamID;

                    sql.FactionDiscordTables.Add(factiontable);
                    await sql.SaveChangesAsync();
                }

                await response.RespondAsync(msg.Response);

            }


        }




        private FactionDiscordMessage ProcessReply(Msg Received, bool success)
        {
            if (Received == null || !Received.GetMessage(out FactionDiscordMessage msg))
                return null;

            return msg;
        }

        [SlashCommand("listmembers", "Lists the members of your faction and pending applicants")]
        public async Task ListMembers()
        {
            if (!configService.DiscordConfigs.EnableFactionDiscord)
            {
                await RespondAsync("This feature is not enabled");
                return;
            }

            if (!await CanRunAsync(Context))
                return;


            //defer async
            DiscordResponse response = new DiscordResponse(Context);
            await response.DeferAsync();

            if (!onlineServers.TryGetFirstSyncedServer(out Server server))
            {
                await response.RespondAsync("There are no synced servers online! Please try again later!");
                return;
            }

            if (!SQLService.TryOpenConnection(out SqlConnection sql))
            {
                await response.RespondAsync("Database is unavailable! Please try again later!");
                return;
            }

            FactionDiscordMessage msg;
            using (sql)
            {
                IdentityTable id = await sql.GetIdentity(Context.Interaction.User.Id);
                msg = new FactionDiscordMessage(FactionDiscordMessage.MessageType.ListMembers);
                msg.SteamID = id.SteamID;
            }
            msg = await msg.DirectSendToServer<FactionDiscordMessage>(DirectMsgType.DiscordFactionLink, ProcessReply, server.Serializable);

            if (msg == null)
            {
                await response.RespondAsync($"{server.Name} did not respond. Please try again later!");
                return;
            }

            await response.RespondAsync(msg.Response);

        }

        [SlashCommand("promote", "Promotes a player in the faction to leader")]
        public async Task PromotePlayer([Summary("player", "Player name, SteamID, or @mention")] string player)
        {
            await RunModerationAsync(FactionDiscordMessage.MessageType.PromoteMember, player);
        }

        [SlashCommand("demote", "Demotes a faction leader to member")]
        public async Task DemotePlayer([Summary("player", "Player name, SteamID, or @mention")] string player)
        {
            await RunModerationAsync(FactionDiscordMessage.MessageType.DemoteMember, player);
        }

        [SlashCommand("kick", "Removes a player from the faction")]
        public async Task KickPlayer([Summary("player", "Player name, SteamID, or @mention")] string player)
        {
            await RunModerationAsync(FactionDiscordMessage.MessageType.KickMember, player);
        }

        /// Shared path for promote/demote/kick: resolves the target, forwards the request to the game server
        private async Task RunModerationAsync(FactionDiscordMessage.MessageType type, string player)
        {
            if (!configService.DiscordConfigs.EnableFactionDiscord)
            {
                await RespondAsync("This feature is not enabled");
                return;
            }

            if (!await CanRunAsync(Context))
                return;

            //defer async
            DiscordResponse response = new DiscordResponse(Context);
            await response.DeferAsync();

            if (!onlineServers.TryGetFirstSyncedServer(out Server server))
            {
                await response.RespondAsync("There are no synced servers online! Please try again later!");
                return;
            }

            if (!SQLService.TryOpenConnection(out SqlConnection sql))
            {
                await response.RespondAsync("Database is unavailable! Please try again later!");
                return;
            }

            FactionDiscordMessage msg;
            using (sql)
            {
                IdentityTable target = await sql.GetIdentityFromDiscordArg(player);
                if (target == null)
                {
                    await response.RespondAsync($"Could not find a registered player matching **{player}**!");
                    return;
                }

                IdentityTable id = await sql.GetIdentity(Context.Interaction.User.Id);
                msg = new FactionDiscordMessage(type);
                msg.SteamID = id.SteamID;
                msg.TargetSteamID = target.SteamID;
            }

            msg = await msg.DirectSendToServer<FactionDiscordMessage>(DirectMsgType.DiscordFactionLink, ProcessReply, server.Serializable);

            if (msg == null)
            {
                await response.RespondAsync($"{server.Name} did not respond. Please try again later!");
                return;
            }

            await response.RespondAsync(msg.Response);
        }

        [SlashCommand("chatunlink", "Unbinds the faction's chat from discord")]
        public async Task ChatUnLink()
        {
            if (!await CanRunAsync(Context) || !SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            using (sql)
            {
                FactionDiscordTable faction = await sql.GetFactionByChannel(Context.Interaction.ChannelId.Value);
                if (faction == null)
                {
                    await RespondAsync($"This channel is not linked to any faction chat.");
                    return;
                }

                if (faction.FounderDiscordID == Context.Interaction.User.Id)
                {
                    sql.RemoveFactionChat(faction);
                    await sql.SaveChangesAsync();
                    await RespondAsync($"Unlinked [{faction.Tag}] {faction.Name} from this channel!");
                }
                else
                {
                    await RespondAsync($"Only the Faction Founder can unlink this chat.");
                }
            }
        }


    }
}
