using System;
using System.Threading;
using System.Threading.Tasks;
using Discord;
using Discord.WebSocket;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NGController.Web.Configs;

namespace NGController.Web.Services
{
    /// Discord bot connection. For now it only logs in and shows Online while the web host is running.
    /// Config is read through IControllerConfigService; nothing is static.
    public class DiscordService : IHostedService, IDisposable
    {
        private readonly IControllerConfigService configs;
        private readonly ILogger<DiscordService> logger;
        private readonly DiscordSocketClient client;
        private readonly SemaphoreSlim connectLock = new SemaphoreSlim(1, 1);

        public DiscordService(IControllerConfigService configs, ILogger<DiscordService> logger)
        {
            this.configs = configs;
            this.logger = logger;

            client = new DiscordSocketClient(new DiscordSocketConfig
            {
                GatewayIntents = GatewayIntents.Guilds,
                LogLevel = LogSeverity.Info,
            });

            client.Log += OnClientLog;
            client.Connected += OnConnected;
            client.Ready += OnConnected;
            client.Disconnected += OnDisconnected;
        }

        public bool IsConnected => client.ConnectionState == ConnectionState.Connected;

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            configs.DiscordConfigChanged += OnDiscordConfigChanged;
            await ConnectIfConfiguredAsync();
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            configs.DiscordConfigChanged -= OnDiscordConfigChanged;
            await DisconnectAsync();
        }

        /// Saved Discord settings (enable flag, token) take effect immediately.
        private void OnDiscordConfigChanged(BaseDiscordConfig updated)
        {
            _ = ReconnectAsync();
        }

        private async Task ReconnectAsync()
        {
            await DisconnectAsync();
            await ConnectIfConfiguredAsync();
        }

        private async Task ConnectIfConfiguredAsync()
        {
            await connectLock.WaitAsync();
            try
            {
                var discordConfig = configs.DiscordConfigs;
                if (!discordConfig.EnableDiscord)
                {
                    logger.LogInformation("Discord is disabled in config. Not connecting.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(discordConfig.BotToken))
                {
                    logger.LogWarning("No Discord bot token set. Add it to Data/Configs/DiscordConfig.cfg to connect.");
                    return;
                }

                if (client.LoginState == LoginState.LoggedIn)
                    return;

                await client.LoginAsync(TokenType.Bot, discordConfig.BotToken);
                await client.StartAsync();
            }
            catch (Exception ex)
            {
                // A bad token or network failure must not stop the web host
                logger.LogError(ex, "Failed to start the Discord bot.");
            }
            finally
            {
                connectLock.Release();
            }
        }

        private async Task DisconnectAsync()
        {
            await connectLock.WaitAsync();
            try
            {
                if (client.LoginState == LoginState.LoggedOut)
                    return;

                await client.StopAsync();
                await client.LogoutAsync();
                logger.LogInformation("Discord bot disconnected.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while disconnecting the Discord bot.");
            }
            finally
            {
                connectLock.Release();
            }
        }

        private async Task OnConnected()
        {
            await client.SetStatusAsync(UserStatus.Online);
            await client.SetGameAsync("Nexus Controller", type: ActivityType.Watching);
            logger.LogInformation("Discord bot online.");
        }

        private Task OnDisconnected(Exception ex)
        {
            logger.LogWarning(ex, "Discord bot disconnected. Discord.Net will try to reconnect.");
            return Task.CompletedTask;
        }

        private Task OnClientLog(LogMessage message)
        {
            var level = message.Severity switch
            {
                LogSeverity.Critical => LogLevel.Critical,
                LogSeverity.Error => LogLevel.Error,
                LogSeverity.Warning => LogLevel.Warning,
                LogSeverity.Debug => LogLevel.Debug,
                LogSeverity.Verbose => LogLevel.Trace,
                _ => LogLevel.Information,
            };

            logger.Log(level, message.Exception, "[Discord.Net] {Message}", message.Message);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            client.Dispose();
            connectLock.Dispose();
        }
    }
}
