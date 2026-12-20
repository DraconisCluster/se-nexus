using System.Collections.Generic;
using NGController.Web.Configs;

namespace NGController.Web.Services
{
    public enum ConfigIssueSeverity
    {
        Warning,
        Error
    }

    public sealed record ConfigIssue(ConfigIssueSeverity Severity, string Field, string Message);

    /// Checks config values before they are saved. Errors block the save; warnings are shown but do not.
    public sealed class ConfigValidator
    {
        public List<ConfigIssue> ValidateMain(BaseConfig config)
        {
            var issues = new List<ConfigIssue>();

            if (config.SubSyncPort == 0)
                issues.Add(Error(nameof(config.SubSyncPort), "Sub sync port must be set."));
            if (config.PubSyncPort == 0)
                issues.Add(Error(nameof(config.PubSyncPort), "Pub sync port must be set."));
            if (config.DirectCommsPort == 0)
                issues.Add(Error(nameof(config.DirectCommsPort), "Direct comms port must be set."));

            if (config.SubSyncPort != 0 && config.SubSyncPort == config.PubSyncPort
                || config.SubSyncPort != 0 && config.SubSyncPort == config.DirectCommsPort
                || config.PubSyncPort != 0 && config.PubSyncPort == config.DirectCommsPort)
            {
                issues.Add(Error("Ports", "Sub sync, pub sync and direct comms ports must all be different."));
            }

            if (config.SQLPort < 1 || config.SQLPort > 65535)
                issues.Add(Error(nameof(config.SQLPort), "SQL port must be between 1 and 65535."));

            if (string.IsNullOrWhiteSpace(config.SQLHost))
                issues.Add(Warning(nameof(config.SQLHost), "SQL host is empty."));

            if (config.EnableNetworkEncryption && string.IsNullOrEmpty(config.NetworkEncryptionKey))
                issues.Add(Error(nameof(config.NetworkEncryptionKey), "Network encryption is on but no key is set."));

            return issues;
        }

        public List<ConfigIssue> ValidateDiscord(BaseDiscordConfig config)
        {
            var issues = new List<ConfigIssue>();

            if (config.PingLimit < 0)
                issues.Add(Error(nameof(config.PingLimit), "Ping limit cannot be negative."));

            if (config.EnableDiscord && string.IsNullOrWhiteSpace(config.BotToken))
                issues.Add(Warning(nameof(config.BotToken), "Discord is enabled but no bot token is set."));

            return issues;
        }

        private static ConfigIssue Error(string field, string message) => new ConfigIssue(ConfigIssueSeverity.Error, field, message);
        private static ConfigIssue Warning(string field, string message) => new ConfigIssue(ConfigIssueSeverity.Warning, field, message);
    }
}
