using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;
using Wpf.Ui.Controls;

namespace NGController.ViewModels.Discord
{
    public partial class DiscordViewModel : ObservableObject, INavigationAware
    {
        public BaseConfig Config { get; }

        public BaseDiscordConfig DiscordConfig { get; private set; }

        public ScriptsConfig ScriptsConfig { get; }

        public DiscordViewModel(DiscordService service, ControllerConfigService configService, ScriptService scripts)
        {
            ScriptsConfig = scripts.Configs;
            Config = configService.MainConfigs;
            DiscordConfig = service.Configs;
        }

        public void OnNavigatedFrom()
        {

        }

        public void OnNavigatedTo()
        {

        }
    }
}
