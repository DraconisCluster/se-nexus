using NGController.ViewModels.Discord;
using System.Windows;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.DiscordPages
{
    /// <summary>
    /// Interaction logic for ClusterSetup.xaml
    /// </summary>
    public partial class DiscordSetupPage : INavigableView<DiscordViewModel>
    {
        public DiscordViewModel ViewModel { get; }

        public DiscordSetupPage(DiscordViewModel viewModel)
        {
            ViewModel = viewModel;
            this.DataContext = this;
            InitializeComponent();
            DiscordBotTokenBox.Password = viewModel.DiscordConfig.BotToken;
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            ViewModel.DiscordConfig.BotToken = DiscordBotTokenBox.Password;
        }
    }
}
