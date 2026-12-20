using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;

namespace NGController.ViewModels.NexusSetup
{
    public partial class GatesViewModel : ObservableObject
    {
        public BaseConfig Config { get; }

        public GatesViewModel(ControllerConfigService configService, ScriptService scripts)
        {
            scriptService = scripts.Configs;
            Config = configService.MainConfigs;
        }

        public ScriptsConfig scriptService { get; }

        [ObservableProperty]
        public Gate _selectedGate = null;




    }
}
