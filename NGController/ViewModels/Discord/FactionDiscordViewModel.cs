using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;

namespace NGController.ViewModels.Discord
{
    public partial class FactionDiscordViewModel : ObservableObject
    {
        public BaseConfig Config { get; }

        public BaseDiscordConfig DiscordConfig { get; private set; }

        public ScriptsConfig ScriptsConfig { get; }

        public FactionDiscordViewModel(DiscordService service, ControllerConfigService configService, ScriptService scripts)
        {
            ScriptsConfig = scripts.Configs;
            Config = configService.MainConfigs;
            DiscordConfig = service.Configs;
        }
    }
}
