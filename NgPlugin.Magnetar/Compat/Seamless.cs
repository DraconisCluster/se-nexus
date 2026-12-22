using System;
using System.Linq;
using System.Reflection;

namespace SeamlessClient
{
    /// <summary>
    /// What the server needs from SeamlessClient's plugin class. The class itself is a client plugin, and must not be
    /// compiled in: Magnetar would find two plugins in this assembly.
    /// </summary>
    internal static class Seamless
    {
        public const ushort SeamlessClientNetId = 2936;

        /// <summary>The version of the SeamlessClient submodule, set by the project file.</summary>
        public static Version SeamlessVersion { get; } = Version.Parse(typeof(Seamless).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == nameof(SeamlessVersion)).Value);
    }
}
