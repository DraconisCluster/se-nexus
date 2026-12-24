using System.Collections.Generic;
using System.Linq;
using NLog;
using NLog.Config;
using NLog.Targets;
using MagnetarLogger = PluginSdk.Logging.Logger;

namespace NGPlugin
{
    /// <summary>
    /// Sends the plugin's NLog output to the Magnetar log, or to Quasar when it manages the server. Magnetar does not
    /// configure NLog for plugins, so without this nothing would be logged.
    /// </summary>
    internal sealed class MagnetarLogTarget : TargetWithLayout
    {
        private readonly MagnetarLogger logger = MagnetarLogger.Create("Nexus");
        private readonly HashSet<string> names;

        private MagnetarLogTarget()
        {
            Name = "Nexus";
            Layout = "${logger:shortName=true}: ${message}";

            // Loggers are named after their class. Leave those of other plugins alone.
            names = new HashSet<string>(typeof(MagnetarLogTarget).Assembly.GetTypes().SelectMany(x => new[] { x.Name, x.FullName })) { "Nexus" };
        }

        public static void Install()
        {
            LoggingConfiguration config = LogManager.Configuration ?? new LoggingConfiguration();
            config.AddRule(LogLevel.Info, LogLevel.Fatal, new MagnetarLogTarget());
            LogManager.Configuration = config;
        }

        protected override void Write(LogEventInfo entry)
        {
            if (names.Contains(entry.LoggerName))
                logger.Log(ToLevel(entry.Level), RenderLogEvent(Layout, entry), entry.Exception);
        }

        private static PluginSdk.Logging.LogLevel ToLevel(LogLevel level)
        {
            if (level == LogLevel.Fatal)
                return PluginSdk.Logging.LogLevel.Critical;
            if (level == LogLevel.Error)
                return PluginSdk.Logging.LogLevel.Error;
            if (level == LogLevel.Warn)
                return PluginSdk.Logging.LogLevel.Warning;
            return PluginSdk.Logging.LogLevel.Info;
        }
    }
}
