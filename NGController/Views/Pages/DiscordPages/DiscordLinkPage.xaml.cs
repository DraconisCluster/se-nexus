using NGController.ViewModels.Discord;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.DiscordPages
{
    /// <summary>
    /// Interaction logic for DiscordLinkPage.xaml
    /// </summary>
    public partial class DiscordLinkPage : INavigableView<DiscordLinkViewModel>
    {
        public DiscordLinkViewModel ViewModel { get; }


        public DiscordLinkPage(DiscordLinkViewModel viewModel)
        {
            ViewModel = viewModel;
            this.DataContext = this;

            InitializeComponent();
           
        }
    }
}
