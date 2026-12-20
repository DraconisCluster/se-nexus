using NGController.Configs;
using NGController.Services;
using System;
using System.Windows;
using Wpf.Ui;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace NGController.Views.Windows
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : INavigationWindow
    {
        //If this file is broken and project builds, delete the obj folder

        public ViewModels.MainWindowViewModel ViewModel
        {
            get;
        }

        public BaseConfig Config => ViewModel.Config;

        private readonly AutoUpdateService updater;

        public MainWindow(NexusService nService, ViewModels.MainWindowViewModel viewModel, IPageService pageService, INavigationService navigationService, ISnackbarService snackbarService, AutoUpdateService updater)
        {
            this.updater = updater;
            ViewModel = viewModel;
            DataContext = this;

            

            InitializeComponent();


            snackbarService.SetSnackbarPresenter(SnackbarPresenter);
            SetPageService(pageService);
            this.Loaded += MainWindow_Loaded;
            
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            this.Navigate(typeof(Views.Pages.DashboardPage));

#if RELEASE
            await updater.CheckForUpdates();
#endif
        }




        public INavigationView GetNavigation() => NavigationView;

        public bool Navigate(Type pageType) => NavigationView.Navigate(pageType);

        public void SetServiceProvider(IServiceProvider serviceProvider)
        {
            throw new NotImplementedException();
        }

        public void SetPageService(IPageService pageService) => NavigationView.SetPageService(pageService);

        public void ShowWindow() => Show();

        private void NavigationView_PaneClosed(NavigationView sender, RoutedEventArgs args)
        {

        }

        private void NavigationView_PaneOpened(NavigationView sender, RoutedEventArgs args)
        {
           
        }

        private void NavigationView_SelectionChanged(NavigationView sender, RoutedEventArgs args)
        {

        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if(ViewModel.CurrentTheme == Wpf.Ui.Appearance.ApplicationTheme.Dark)
            {
                ViewModel.CurrentTheme = ApplicationTheme.Light;
            }
            else
            {
                ViewModel.CurrentTheme = ApplicationTheme.Dark;
            }

            ApplicationThemeManager.Apply(ViewModel.CurrentTheme);
        }

        private void FluentWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            Environment.Exit(0);
        }

        public void CloseWindow()
        {
            
        }


    }
}