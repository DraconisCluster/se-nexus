using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;
using NexusAPI.ConfigAPI;

namespace NGController.ViewModels.NexusSetup
{
    public partial class WarpsViewModel : ObservableObject
    {
        public BaseConfig Config { get; }

        [ObservableProperty]
        private WarpData selectedWarp = null;

        public WarpsViewModel(ControllerConfigService configService)
        {
            Config = configService.MainConfigs;
        }
    }
}
