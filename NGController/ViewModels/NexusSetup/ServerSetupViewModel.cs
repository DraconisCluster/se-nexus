using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;
using NGController.Utils;

namespace NGController.ViewModels.NexusSetup
{
    public partial class ServerSetupViewModel : ObservableObject
    {
        public ScriptsConfig scriptService { get; }
        public BaseConfig Config { get; }

        public ServerSetupViewModel(ControllerConfigService configService, ScriptService scripts)
        {
            scriptService = scripts.Configs;
            Config = configService.MainConfigs;
        }

        [ObservableProperty]
        public Server _selectedServer = null;

        [ObservableProperty]
        public ObservableCollectionCopy<ServerConfigGroup> _selectableGroups;

    }
}
