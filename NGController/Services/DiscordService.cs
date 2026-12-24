using Discord;
using Discord.Interactions;
using Discord.Net;
using Discord.WebSocket;
using Newtonsoft.Json;
using NGController.Configs;
using NLog;
using System;
using System.Linq;
using System.Threading.Tasks;
using NGController.Discord;
using System.Text.RegularExpressions;
using NGController.Discord.Commands;
using NGController.Logging;

namespace NGController.Services
{
    public class DiscordService : ControllerServiceAPI
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        private static Regex CommandHandlerScanner = new Regex(@"^[^\s]+");
        public DiscordMessageSystem msgSystem;

        private int previousPlayers = -1;
        private int previousOnlineServers = -1;

        public BaseDiscordConfig Configs => _configService.DiscordConfigs;

        private readonly ControllerConfigService _configService;
        public DiscordSocketClient dClient { get; }


        private InteractionService _interactionService;
        private bool _interactionServiceInitialized = false;

        public SocketGuild mainGuild { get; private set; }
      
        public ControllerSQLService DBService;
        private System.Timers.Timer _msgTimer;
       

        private IServiceProvider _serviceProvider;

        public bool isRunning { get; private set; } = false;

        /* Discord Configs */
        public static DiscordSocketConfig getDiscordConfigs()
        {
            DiscordSocketConfig config = new DiscordSocketConfig();
            config.GatewayIntents = GatewayIntents.AllUnprivileged | GatewayIntents.MessageContent;
            config.UseInteractionSnowflakeDate = false;

            return config;
        }



        public DiscordService(IServiceProvider provider, ControllerConfigService configs, ControllerSQLService database, DiscordSocketClient client)
        {
            DBService = database;
            dClient = client;
            _serviceProvider = provider;
            _configService = configs;

            msgSystem = new DiscordMessageSystem(database, configs, client);

            // The "Enable Discord" setting starts and stops the bot while the controller runs.
            Configs.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(BaseDiscordConfig.EnableDiscord))
                    _ = ToggleRunStateAsync(Configs.EnableDiscord);
            };
            _interactionService = new InteractionService(dClient.Rest, getInteractionConfigs());
            _interactionService.Log += _interactionService_Log;

           
            dClient.Log += _client_Log;
            dClient.Ready += _client_Ready;
            dClient.Connected += _client_Connected;
            dClient.Disconnected += _client_Disconnected;
            dClient.MessageReceived += _client_MessageReceived;
            dClient.InteractionCreated += _client_InteractionCreated1;
        }





        public async Task ToggleRunStateAsync(bool runState)
        {

            try
            {

                if (dClient == null || Configs == null)
                    return;

                //By Default, stop the service
                if (dClient != null && isRunning)
                {
                    isRunning = false;
                    await dClient.SetStatusAsync(UserStatus.Idle);
                    previousPlayers = 0;
                    previousPlayers = 0;

                    Log.Info("Stopping the Discord Service...", LogColor.DeepSkyBlue);

                    await dClient.StopAsync();
                }

                if (runState && !isRunning)
                {
                    //Start Service
                    isRunning = true;
                    
                    if (string.IsNullOrEmpty(Configs.BotToken))
                        return;


                    try
                    {
                        if (dClient.LoginState == LoginState.LoggedOut)
                        {
                            await dClient.LoginAsync(TokenType.Bot, Configs.BotToken);
                        }


                        await dClient.StartAsync();
                        Log.Info("Starting Discord Services...", LogColor.DeepSkyBlue);

                    }
                    catch (Exception ex)
                    {
                        Log.Fatal($"Error: {ex}");
                    }

                }
            }catch(Exception ex)
            {
                Log.Fatal(ex);
            }
        }

        public override async Task StartService()
        {
            await ToggleRunStateAsync(Configs.EnableDiscord);
        }

        public override async Task StopService()
        {
            await ToggleRunStateAsync(false);
            await dClient.DisposeAsync();
        }

        public override void StartNetworking()
        {
            msgSystem.StartNetworking();
            base.StartNetworking();
        }


      

        public static InteractionServiceConfig getInteractionConfigs()
        {
            return new InteractionServiceConfig() { AutoServiceScopes = true };
        }

        public async void SetOnlineServerStatus(int players, int onlineServers, int totalServers, bool force = false)
        {

            if (dClient == null || !isRunning || (previousPlayers == players && previousOnlineServers == onlineServers))
                    return;
            


            previousPlayers = players;
            previousOnlineServers = onlineServers;

            //Online
            //Players
            await dClient.SetGameAsync($"{players} Online | {onlineServers}/{totalServers} Servers", type: ActivityType.Watching);
        }



        #region DiscordEvents

        private async Task _client_Connected()
        {
            await dClient.SetGameAsync("Starting Services", type: ActivityType.Watching);
            await dClient.SetStatusAsync(UserStatus.Online);

            //Reset discord status
            previousPlayers = -1;
        }
        private Task _client_Disconnected(Exception arg)
        {
            Log.Warn("Discord Bot Disconnected...");
            return Task.CompletedTask;
        }
        private async Task _client_Ready()
        {
            //Event is fired when guild data is finished downloading
            mainGuild = dClient.Guilds.First();
            AddInteractionServices();
            return;
        }

        private Task _interactionService_Log(LogMessage arg)
        {
            Log.Warn(arg.Exception);
            return Task.CompletedTask;
        }

        private async Task _client_InteractionCreated1(SocketInteraction arg)
        {

            Log.Info($"Interaction is {arg.GetType()}");
            switch (arg)
            {

                case SocketSlashCommand slashCmd:
                    Log.Info("Interaction is socket");
                    var slash = new SocketInteractionContext<SocketSlashCommand>(dClient, slashCmd);
                    await _interactionService.ExecuteCommandAsync(slash, _serviceProvider);
                    break;

                case SocketModal socketModel:
                    Log.Info("Interaction is Modal");
                    var modal = new SocketInteractionContext<SocketModal>(dClient, socketModel);
                    await _interactionService.ExecuteCommandAsync(modal, _serviceProvider);
                    break;

                case SocketMessageComponent socketMsgComponent:
                    Log.Info("Interaction is component");
                    var component = new SocketInteractionContext<SocketMessageComponent>(dClient, socketMsgComponent);
                    await _interactionService.ExecuteCommandAsync(component, _serviceProvider);
                    break;



                default:
                    Log.Error($"Unkown command type {arg.GetType()}");
                    break;
            }

            Log.Info("Finished cmd");


            return;
        }


        private Task _client_MessageReceived(SocketMessage arg)
        {
            return msgSystem.ProcessIncomingDiscordMsg(arg);
        }

        
        private Task _client_Log(LogMessage arg)
        {
            switch (arg.Severity)
            {
                case LogSeverity.Warning:
                    Log.Warn($"{arg.Message}");
                    break;

                case LogSeverity.Error:
                    Log.Error($"{arg.Message}");
                    break;

                case LogSeverity.Critical:
                    Log.Fatal($"{arg.Message}");
                    break;

                default:
                    Log.Info($"{arg.Message}", LogColor.DeepSkyBlue);
                    break;
            }

            return Task.CompletedTask;
        }

        #endregion

        private async void AddInteractionServices()
        {
            if (_interactionServiceInitialized)
                return;

            await _interactionService.AddModuleAsync<ControllerCommands>(_serviceProvider);
            await _interactionService.AddModuleAsync<FactionBridgeCommands>(_serviceProvider);

            #if DEBUG
            //Guild registration updates instantly, global registration can take up to an hour
            await _interactionService.RegisterCommandsToGuildAsync(mainGuild.Id, true);
            #else
            await _interactionService.RegisterCommandsGloballyAsync(true);
            #endif




            _interactionServiceInitialized = true;
        }


        private async void createSlashCommand()
        {

            // Next, lets create our slash command builder. This is like the embed builder but for slash commands.
            var guildCommand = new SlashCommandBuilder();

            // Note: Names have to be all lowercase and match the regular expression ^[\w-]{3,32}$
            guildCommand.WithName("first-command");


            // Descriptions can have a max length of 100.
            guildCommand.WithDescription("This is my first guild slash command!");
            guildCommand.AddOption("user", ApplicationCommandOptionType.User, "The users whos roles you want to be listed.", true);


            // Let's do our global command
            var globalCommand = new SlashCommandBuilder();
            globalCommand.WithName("first-global-command");
            globalCommand.WithDescription("This is my first global slash command");



            try
            {
                // Now that we have our builder, we can call the CreateApplicationCommandAsync method to make our slash command.
                await mainGuild.CreateApplicationCommandAsync(guildCommand.Build());

                // With global commands we don't need the guild.
                await dClient.CreateGlobalApplicationCommandAsync(globalCommand.Build());
                // Using the ready event is a simple implementation for the sake of the example. Suitable for testing and development.
                // For a production bot, it is recommended to only run the CreateGlobalApplicationCommandAsync() once for each command.
            }
            catch (HttpException exception)
            {
                // If our command was invalid, we should catch an ApplicationCommandException. This exception contains the path of the error as well as the error message. You can serialize the Error field in the exception to get a visual of where your error is.
                var json = JsonConvert.SerializeObject(exception.Errors, Formatting.Indented);

                // You can send this error somewhere or just print it to the console, for this example we're just going to print it.
                Console.WriteLine(json);
            }




        }

    }
}
