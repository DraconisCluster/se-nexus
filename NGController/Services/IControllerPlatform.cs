using System;

namespace NGController.Services
{
    /// <summary>
    /// What the controller services need from the app they run in: the WPF app or the headless host.
    /// </summary>
    public interface IControllerPlatform
    {
        void ShowError(string title, string message);

        /// <summary>
        /// Runs <paramref name="tick"/> every <paramref name="interval"/> until disposed. Ticks never overlap. In the WPF app
        /// this must be called on the UI thread, and the ticks run there.
        /// </summary>
        IDisposable StartTimer(TimeSpan interval, Action tick);
    }
}
