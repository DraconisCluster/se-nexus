using CommunityToolkit.Mvvm.ComponentModel;
using NexusAPI.ConfigAPI;
using NGController.Configs;
using NGController.Services;
using System;

namespace NGController.ViewModels.NexusSetup
{
    public partial class SectorSetupViewModel : ObservableObject
    {
        public BaseConfig Config { get; }

        public SectorSetupViewModel(ControllerConfigService configService, ScriptService scripts)
        {
            scriptService = scripts.Configs;
            Config = configService.MainConfigs;
        }
        public ScriptsConfig scriptService { get; }


        [ObservableProperty]
        public Sector _selectedSector = null;

        public Array SectorEnumValues => Enum.GetValues(typeof(SectorShapeEnum));

        public Array SectorTextureValues => Enum.GetValues(typeof(SectorBorderTexture));


    }
}
