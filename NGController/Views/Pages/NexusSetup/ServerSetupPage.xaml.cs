using NGController.Configs;
using NGController.Utils;
using NGController.ViewModels.NexusSetup;
using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.NexusSetup
{
    /// <summary>
    /// Interaction logic for ClusterSetup.xaml
    /// </summary>
    public partial class ServerSetupPage : INavigableView<ServerSetupViewModel>
    {
        public ServerSetupViewModel ViewModel { get; }
        private ISnackbarService snackBarService;

        public ServerSetupPage(ServerSetupViewModel viewModel, ISnackbarService snackBarService)
        {
            this.ViewModel = viewModel;
            this.DataContext = this;
            this.snackBarService = snackBarService;
            viewModel.SelectableGroups = new ObservableCollectionCopy<ServerConfigGroup>(new ServerConfigGroup() { GroupName = "NONE", ID = 1 }, viewModel.Config.ConfiguredSettings);

            InitializeComponent();
            Server.AnyServerValidationChanged += Server_AnyServerValidationChanged;
            




        }

        private void Server_AnyServerValidationChanged(object sender, string e)
        {
            snackBarService.Show("Server Error", $"{e}", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), TimeSpan.FromSeconds(10));
        }

        private void SelectedServer_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            throw new NotImplementedException();
        }

        private void AddNewServer_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            System.Collections.ObjectModel.ObservableCollection<Server> configuredServers = ViewModel.Config.ConfiguredServers;
            Server server = new Server();
            if (configuredServers.Count > 0)
            {
                byte max = configuredServers.Max(x => x.ServerID);
                if (max < Server.MaxServerId)
                    server.ServerID = (byte)(max + 1);
            }
            else
            {
                server.ServerID = 2;
            }
            configuredServers.Add(server);
            ViewModel.Config.RefreshModel();
        }

        private void DeleteServer_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (ViewModel.SelectedServer == null)
                return;

            ViewModel.Config.ConfiguredServers.Remove(ViewModel.SelectedServer);
        }

        private void ServerSetup_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ServerDataGrid.SelectedItems.Count == 0)
            {
                ServerConfigGrid.Visibility = System.Windows.Visibility.Hidden;
                ConfigGridTitle.Visibility = System.Windows.Visibility.Hidden;
            }
            else
            {


                ServerConfigGrid.Visibility = System.Windows.Visibility.Visible;
                ConfigGridTitle.Visibility= System.Windows.Visibility.Visible;
                ViewModel.SelectedServer = (Server)ServerDataGrid.SelectedItem;
                ViewModel.SelectedServer.RefreshModel();
            }
            
        }

        private void ServerView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void ServerView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {

        }
    }
}
