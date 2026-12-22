using NLog;

namespace System.Windows.Forms
{
    /// <summary>NexusAPI reports config save errors in a message box. A dedicated server logs them instead.</summary>
    internal static class MessageBox
    {
        public static void Show(string text, string caption) => LogManager.GetLogger("Nexus").Error("{0}", text);
    }
}
