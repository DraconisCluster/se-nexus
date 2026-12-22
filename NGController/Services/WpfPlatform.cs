using System;
using System.Windows.Threading;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace NGController.Services
{
    public class WpfPlatform : IControllerPlatform
    {
        private readonly ISnackbarService _snackbar;

        public WpfPlatform(ISnackbarService snackbar)
        {
            _snackbar = snackbar;
        }

        public void ShowError(string title, string message)
        {
            _snackbar.Show(title, message, ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircleSettings20), TimeSpan.FromSeconds(10));
        }

        public IDisposable StartTimer(TimeSpan interval, Action tick)
        {
            DispatcherTimer timer = new DispatcherTimer { Interval = interval };
            timer.Tick += (s, e) => tick();
            timer.Start();
            return new TimerHandle(timer);
        }

        private sealed class TimerHandle : IDisposable
        {
            private readonly DispatcherTimer _timer;

            public TimerHandle(DispatcherTimer timer)
            {
                _timer = timer;
            }

            public void Dispose() => _timer.Stop();
        }
    }
}
