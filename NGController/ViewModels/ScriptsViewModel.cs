using CommunityToolkit.Mvvm.ComponentModel;
using NGController.Configs;
using NGController.Services;
using System.Collections.ObjectModel;
using Wpf.Ui.Controls;

namespace NGController.ViewModels
{
    public partial class ScriptsViewModel : ObservableObject, INavigationAware
    {

        public ScriptsConfig Config => _scripts.Configs;

        public string ScriptsFolderPath => _scripts.ScriptsFolder;

        public string PrefabFolderPath => _scripts.PrefabsFolder;

        public ObservableCollection<string> shipPrefabs => _scripts.prefabShips;


        private readonly ScriptService _scripts;

        public ScriptsViewModel(ScriptService service)
        {
            _scripts = service;

        }


        public void OnNavigatedFrom()
        {

        }

        public void OnNavigatedTo()
        {

        }

        public void OnExecute(bool test)
        {

        }
    }

}
