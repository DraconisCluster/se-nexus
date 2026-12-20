using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;

namespace NGController.ViewModels.NexusSetup
{
    public partial class ClusterSetupViewModel : ObservableObject
    {
        public BaseConfig Config { get; }

        [ObservableProperty]
        public Cluster _selectedCluster = null;


        public ClusterSetupViewModel(ControllerConfigService configService)
        {
            Config = configService.MainConfigs;
            
        }

    }
}
