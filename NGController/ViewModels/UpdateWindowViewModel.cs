using CommunityToolkit.Mvvm.ComponentModel;
using System;

namespace NGController.ViewModels
{
    public partial class UpdateWindowViewModel : ObservableObject
    {
        [ObservableProperty]
        public Version _InstalledVersion;

        [ObservableProperty]
        public Version _LatestVersion;

        [ObservableProperty]
        public bool _InstallUpdateResponse;



    }
}
