using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;
using System;
using System.Collections.ObjectModel;
using Wpf.Ui;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace NGController.ViewModels
{
    public partial class MainWindowViewModel : ObservableObject
    {
        private bool _isInitialized = false;
        public BaseConfig Config { get; }



        [ObservableProperty]
        private string _applicationTitle = String.Empty;

        [ObservableProperty]
        private ObservableCollection<NavigationViewItem> _navigationItems = new();

        [ObservableProperty]
        private ObservableCollection<NavigationViewItem> _navigationFooter = new();

        [ObservableProperty]
        private ObservableCollection<MenuItem> _trayMenuItems = new();

        [ObservableProperty]
        private ApplicationTheme _currentTheme = ApplicationTheme.Dark;


        public MainWindowViewModel(INavigationService navigationService, ControllerConfigService configService)
        {
            Config = configService.MainConfigs;
            if (!_isInitialized)
                InitializeViewModel();
        }

        private void InitializeViewModel()
        {
            ApplicationTitle = $"Nexus Controller v{NexusService.Version.ToString(3)}";

            

            NavigationItems = new ObservableCollection<NavigationViewItem>
            {
                new NavigationViewItem("Dashboard", SymbolRegular.Home20, typeof(Views.Pages.DashboardPage)),
                new NavigationViewItem()
                {
                    Content = "Nexus Setup",
                    Icon = new SymbolIcon { Symbol = SymbolRegular.CompassNorthwest20 },
                    MenuItemsSource = new object[]
                    {
                        new NavigationViewItem("Cluster Setup", SymbolRegular.Connected20, typeof(Views.Pages.NexusSetup.ClusterSetupPage)),
                        new NavigationViewItem("Server Setup", SymbolRegular.ViewDesktop20, typeof(Views.Pages.NexusSetup.ServerSetupPage)),
                        new NavigationViewItem("Sector Setup", SymbolRegular.DataSunburst20, typeof(Views.Pages.NexusSetup.SectorSetupPage)),
                        new NavigationViewItem("Gates Setup", SymbolRegular.AutoFitWidth20, typeof(Views.Pages.NexusSetup.GatesPage)),
                        new NavigationViewItem("Warps Setup", SymbolRegular.Location20, typeof(Views.Pages.NexusSetup.WarpsPage)),
                    }

                },


                //new NavigationViewItem("Nexus Setup", SymbolRegular.CompassNorthwest20, typeof(Views.Pages.ServerSetupPage)),
                new NavigationViewItem("Config Groups", SymbolRegular.GroupList20, typeof(Views.Pages.ServerConfigPage)),
                new NavigationViewItem()
                {
                    Content = "Discord",
                    Icon = new SymbolIcon { Symbol = SymbolRegular.Chat20 },
                    MenuItemsSource = new object[]
                    {
                        new NavigationViewItem("Discord Setup", SymbolRegular.ChatSettings20, typeof(Views.Pages.DiscordPages.DiscordSetupPage)),
                        new NavigationViewItem("Discord Linker", SymbolRegular.Link20, typeof(Views.Pages.DiscordPages.DiscordLinkPage)),
                        new NavigationViewItem("Faction Discord", SymbolRegular.ContactCard20, typeof(Views.Pages.DiscordPages.FactionDiscordPage)),
                    }
                },
                new NavigationViewItem("Scripts", SymbolRegular.CodeTextEdit20, typeof(Views.Pages.ScriptsPage)),
            };

            NavigationFooter = new ObservableCollection<NavigationViewItem>
            {
                new NavigationViewItem("Data", SymbolRegular.DatabasePerson20, typeof(Views.Pages.ControllerDataPage)),
                new NavigationViewItem("Plugins", SymbolRegular.PlugConnected20, typeof(Views.Pages.ControllerPluginsPage)),
                new NavigationViewItem("Settings", SymbolRegular.Settings24, typeof(Views.Pages.SettingsPage)),
            };


            TrayMenuItems = new ObservableCollection<MenuItem>
            {
                new MenuItem
                {
                    Header = "Home",
                    Tag = "tray_home"
                }
            };

            _isInitialized = true;
        }
    }
}
