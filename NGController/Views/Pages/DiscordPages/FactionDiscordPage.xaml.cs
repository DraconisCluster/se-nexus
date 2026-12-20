using NGController.ViewModels.Discord;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.DiscordPages
{
    /// <summary>
    /// Interaction logic for FactionDiscordPage.xaml
    /// </summary>
    public partial class FactionDiscordPage : INavigableView<FactionDiscordViewModel>
    {
        public FactionDiscordViewModel ViewModel { get; }

        public FactionDiscordPage(FactionDiscordViewModel viewModel)
        {
            ViewModel = viewModel;
            this.DataContext = this;
            InitializeComponent();
        }

        
    }
}
