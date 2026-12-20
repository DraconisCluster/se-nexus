using CommunityToolkit.Mvvm.ComponentModel;
using NGController.PluginAPI;
using NLog;
using System.Collections.ObjectModel;
using Wpf.Ui.Controls;

namespace NGController.ViewModels
{
    public partial class ControllerPluginsViewModel : ObservableObject, INavigationAware
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();
        public ObservableCollection<LoadedPlugin> controllerPluginAPIs { get; }

        public ControllerPluginsViewModel(PluginLoader plugins)
        {
            controllerPluginAPIs = plugins.AllLoadedPlugins;
        }



        [ObservableProperty]
        private LoadedPlugin selectedPlugin;

        public void OnNavigatedFrom()
        {
           
        }

        public void OnNavigatedTo()
        {
            Log.Debug($"{controllerPluginAPIs.Count} controller plugins loaded");
        }
    }
}
