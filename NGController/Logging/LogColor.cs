namespace NGController.Logging
{
    /// <summary>
    /// Color for a log line, passed as the first log parameter. Does not depend on WPF, so the headless controller can use it.
    /// </summary>
    public readonly record struct LogColor(byte R, byte G, byte B)
    {
        public static readonly LogColor DeepSkyBlue = new LogColor(0, 191, 255);
        public static readonly LogColor Orange = new LogColor(255, 165, 0);
        public static readonly LogColor Coral = new LogColor(255, 127, 80);
    }
}
