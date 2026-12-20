using System;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace NGController.Services
{
    public class SnackBarService : ISnackbarService
    {
        private SnackbarPresenter _presenter;

        private Snackbar _snackbar;
        public TimeSpan DefaultTimeOut { get; set; } = TimeSpan.FromSeconds(5);

        public void SetSnackbarPresenter(SnackbarPresenter contentPresenter)
        {
            _presenter = contentPresenter;
        }

        /// <inheritdoc />
        public SnackbarPresenter GetSnackbarPresenter()
        {
            if (_presenter is null)
            {
                throw new ArgumentNullException($"The SnackbarPresenter didn't set previously.");
            }

            return _presenter;
        }

        /// <inheritdoc />
        public void Show(
            string title,
            string message,
            ControlAppearance appearance,
            IconElement icon,
            TimeSpan timeout
        )
        {
            if (_presenter is null)
            {
                throw new ArgumentNullException($"The SnackbarPresenter didn't set previously.");
            }

            _snackbar ??= new Snackbar(_presenter);

            _snackbar.SetCurrentValue(Snackbar.TitleProperty, title);
            _snackbar.SetCurrentValue(System.Windows.Controls.ContentControl.ContentProperty, message);
            _snackbar.SetCurrentValue(Snackbar.AppearanceProperty, appearance);
            _snackbar.SetCurrentValue(Snackbar.IconProperty, icon);
            _snackbar.SetCurrentValue(
                Snackbar.TimeoutProperty,
                timeout.TotalSeconds == 0 ? DefaultTimeOut : timeout
            );

            _snackbar.Show(true);
        }
    }
}
