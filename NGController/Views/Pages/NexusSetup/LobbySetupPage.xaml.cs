using NGController.Configs;
using NGController.ViewModels.NexusSetup;
using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.NexusSetup
{
    /// <summary>
    /// Interaction logic for LobbySetupPage.xaml
    /// </summary>
    public partial class LobbySetupPage : INavigableView<LobbySetupViewModel>
    {
        public LobbySetupViewModel ViewModel { get; }

        public LobbySetupPage(LobbySetupViewModel viewModel)
        {
            this.ViewModel = viewModel;
            this.DataContext = this;
            InitializeComponent();
        }

        private void LobbiesConfigGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void AddNewLobby_Click(object sender, RoutedEventArgs e)
        {
            Lobby lobby = new Lobby();
            ViewModel.Config.ConfiguredLobbies.Add(lobby);

        }

        private void RemoveLobby_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.SelectedLobby = (Lobby)LobbyConfigGrid.SelectedItem;
        }
    }
}
