// .NET 10 build only: stand-ins for the few WPF types the shared code mentions. WPF does not exist on Linux.
namespace System.Windows.Media
{
    /// <summary>A log line color in Torch's console. Ignored here. Public because controller scripts may log with it.</summary>
    public sealed class SolidColorBrush
    {
        private readonly string name;

        internal SolidColorBrush(string name)
        {
            this.name = name;
        }

        public override string ToString() => name;
    }

    public static class Brushes
    {
        public static SolidColorBrush Coral { get; } = new SolidColorBrush(nameof(Coral));
        public static SolidColorBrush DarkOrange { get; } = new SolidColorBrush(nameof(DarkOrange));
        public static SolidColorBrush DeepSkyBlue { get; } = new SolidColorBrush(nameof(DeepSkyBlue));
        public static SolidColorBrush LimeGreen { get; } = new SolidColorBrush(nameof(LimeGreen));
        public static SolidColorBrush Orange { get; } = new SolidColorBrush(nameof(Orange));
        public static SolidColorBrush Red { get; } = new SolidColorBrush(nameof(Red));
        public static SolidColorBrush SeaGreen { get; } = new SolidColorBrush(nameof(SeaGreen));
        public static SolidColorBrush SpringGreen { get; } = new SolidColorBrush(nameof(SpringGreen));
        public static SolidColorBrush White { get; } = new SolidColorBrush(nameof(White));
        public static SolidColorBrush Yellow { get; } = new SolidColorBrush(nameof(Yellow));
    }
}

namespace System.Windows.Threading
{
    internal enum DispatcherPriority
    {
        DataBind
    }

    /// <summary>Nothing derives from this here, so NexusAPI's SharedViewModel always raises its events directly.</summary>
    internal abstract class DispatcherObject
    {
        public Dispatcher Dispatcher => null;
    }

    internal sealed class Dispatcher
    {
        public bool CheckAccess() => true;

        public void BeginInvoke(Delegate method, DispatcherPriority priority) => method.DynamicInvoke();
    }
}
