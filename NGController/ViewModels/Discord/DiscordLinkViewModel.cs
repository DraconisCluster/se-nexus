using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;

namespace NGController.ViewModels.Discord
{
    public partial class DiscordLinkViewModel : ObservableObject
    {

        public BaseDiscordConfig DiscordConfig { get; private set; }

        public DiscordLinkViewModel(DiscordService service)
        {
            DiscordConfig = service.Configs;
        }
    }
}
