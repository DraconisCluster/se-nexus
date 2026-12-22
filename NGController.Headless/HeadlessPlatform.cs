using NGController.Services;
using NLog;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace NGController
{
    public class HeadlessPlatform : IControllerPlatform
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public void ShowError(string title, string message)
        {
            Log.Error("{0}: {1}", title, message);
        }

        public IDisposable StartTimer(TimeSpan interval, Action tick)
        {
            PeriodicTimer timer = new PeriodicTimer(interval);
            _ = RunAsync(timer, tick);
            return timer;
        }

        private static async Task RunAsync(PeriodicTimer timer, Action tick)
        {
            // Returns false once the timer is disposed
            while (await timer.WaitForNextTickAsync().ConfigureAwait(false))
            {
                try
                {
                    tick();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Timer tick failed");
                }
            }
        }
    }
}
