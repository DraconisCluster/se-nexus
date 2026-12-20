using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;

namespace NGController.ViewModels.NexusSetup
{
    public partial class LobbySetupViewModel : ObservableObject
    {
        public BaseConfig Config { get; }

        public LobbySetupViewModel(ControllerConfigService configService)
        {
            Config = configService.MainConfigs;
        }

        [ObservableProperty]
        public Lobby _selectedLobby = null;

    }
}
