using System;
using System.IO;

namespace NGController
{
    /// <summary>
    /// Stands in for the WPF App class, which the shared controller sources use to find the data folder.
    /// </summary>
    public static class App
    {
        public const string DataDirVariable = "NEXUS_DATA_DIR";

        public static bool RunGUI => false;

        /// <summary>
        /// Folder holding Configs, WorldSaves, Scripts, Prefabs, Plugins and Logs. NEXUS_DATA_DIR if set, otherwise the
        /// folder above the binaries, as in the Windows controller.
        /// </summary>
        public static string ApplicationLocation { get; } = FindDataFolder();

        private static string FindDataFolder()
        {
            string configured = Environment.GetEnvironmentVariable(DataDirVariable);
            if (!string.IsNullOrWhiteSpace(configured))
                return Path.GetFullPath(configured);

            string binaries = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory));
            return Path.GetDirectoryName(binaries) ?? binaries;
        }
    }
}
