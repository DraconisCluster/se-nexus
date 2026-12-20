using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NGController.Web.Configs;

namespace NGController.Web.Services
{
    /// Result of a save attempt. Saved is false when validation found errors or the file could not be written.
    public sealed record ConfigSaveResult(bool Saved, IReadOnlyList<ConfigIssue> Issues);

    public interface IControllerConfigService
    {
        /// Live configs. Read these for current values; never edit them directly.
        BaseConfig MainConfigs { get; }
        BaseDiscordConfig DiscordConfigs { get; }

        string ConfigStoragePath { get; }
        string PlayerDataStoragePath { get; }
        string ScriptsFolder { get; }

        /// Raised after a save replaces the live config.
        event Action<BaseConfig> MainConfigChanged;
        event Action<BaseDiscordConfig> DiscordConfigChanged;

        /// Editable copies for forms. Edit the copy, then pass it to a Save method.
        BaseConfig CloneMainConfigs();
        BaseDiscordConfig CloneDiscordConfigs();

        ConfigSaveResult SaveMainConfigs(BaseConfig draft);
        ConfigSaveResult SaveDiscordConfigs(BaseDiscordConfig draft);

        bool TryGetServer(byte serverID, out Server server);
        bool TryGetServerConfigs(byte serverID, out ServerConfigGroup group);
    }

    /// Owns the controller's config files. Injected as a singleton. Saves are explicit and validated.
    public class ControllerConfigService : IControllerConfigService
    {
        private readonly ILogger<ControllerConfigService> logger;
        private readonly ConfigValidator validator = new ConfigValidator();
        private readonly ConfigStore<BaseConfig> mainStore;
        private readonly ConfigStore<BaseDiscordConfig> discordStore;

        public BaseConfig MainConfigs => mainStore.Data;
        public BaseDiscordConfig DiscordConfigs => discordStore.Data;

        public string ConfigStoragePath { get; }
        public string PlayerDataStoragePath { get; }
        public string ScriptsFolder { get; }

        public event Action<BaseConfig> MainConfigChanged;
        public event Action<BaseDiscordConfig> DiscordConfigChanged;

        public ControllerConfigService(IHostEnvironment env, ILogger<ControllerConfigService> logger)
        {
            this.logger = logger;

            // Same layout as the WPF controller, kept under Data/ so runtime files stay apart from source folders
            string dataRoot = Path.Combine(env.ContentRootPath, "Data");
            PlayerDataStoragePath = Path.Combine(dataRoot, "PlayerData");
            ConfigStoragePath = Path.Combine(dataRoot, "Configs");
            ScriptsFolder = Path.Combine(dataRoot, "Scripts");

            Directory.CreateDirectory(PlayerDataStoragePath);
            Directory.CreateDirectory(ConfigStoragePath);
            Directory.CreateDirectory(ScriptsFolder);

            mainStore = ConfigStore<BaseConfig>.Load(
                Path.Combine(ConfigStoragePath, "NexusControlConfig.cfg"), logger, cfg => cfg.AttachLoadedChildren());
            discordStore = ConfigStore<BaseDiscordConfig>.Load(
                Path.Combine(ConfigStoragePath, "DiscordConfig.cfg"), logger);
        }

        public BaseConfig CloneMainConfigs() => mainStore.Clone();

        public BaseDiscordConfig CloneDiscordConfigs() => discordStore.Clone();

        public ConfigSaveResult SaveMainConfigs(BaseConfig draft)
        {
            var issues = validator.ValidateMain(draft);
            if (HasErrors(issues))
                return new ConfigSaveResult(false, issues);

            try
            {
                mainStore.Replace(draft);
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "Failed to write the main config.");
                issues.Add(new ConfigIssue(ConfigIssueSeverity.Error, "", $"Could not write the file: {ex.Message}"));
                return new ConfigSaveResult(false, issues);
            }

            MainConfigChanged?.Invoke(mainStore.Data);
            return new ConfigSaveResult(true, issues);
        }

        public ConfigSaveResult SaveDiscordConfigs(BaseDiscordConfig draft)
        {
            var issues = validator.ValidateDiscord(draft);
            if (HasErrors(issues))
                return new ConfigSaveResult(false, issues);

            try
            {
                discordStore.Replace(draft);
            }
            catch (IOException ex)
            {
                logger.LogError(ex, "Failed to write the Discord config.");
                issues.Add(new ConfigIssue(ConfigIssueSeverity.Error, "", $"Could not write the file: {ex.Message}"));
                return new ConfigSaveResult(false, issues);
            }

            DiscordConfigChanged?.Invoke(discordStore.Data);
            return new ConfigSaveResult(true, issues);
        }

        public bool TryGetServerConfigs(byte serverID, out ServerConfigGroup group)
        {
            group = null;
            Server ser = MainConfigs.ConfiguredServers.FirstOrDefault(x => x.ServerID == serverID);
            if (ser == null)
                return false;

            group = MainConfigs.ConfiguredSettings.FirstOrDefault(x => x.ID == ser.SelectedConfigGroup);
            return group != null;
        }

        public bool TryGetServer(byte serverID, out Server server)
        {
            server = MainConfigs.ConfiguredServers.FirstOrDefault(x => x.ServerID == serverID);
            return server != null;
        }

        private static bool HasErrors(IEnumerable<ConfigIssue> issues) =>
            issues.Any(i => i.Severity == ConfigIssueSeverity.Error);
    }
}
