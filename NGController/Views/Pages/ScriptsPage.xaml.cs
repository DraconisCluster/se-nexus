using NGController.ViewModels;
using NGController.Scripts;
using NGController.Services;
using NLog;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages
{
    /// <summary>
    /// Interaction logic for DiscordPage.xaml
    /// </summary>
    public partial class ScriptsPage : INavigableView<ScriptsViewModel>
    {
        private static Logger log = LogManager.GetCurrentClassLogger();

        public ScriptsViewModel ViewModel
        {
            get;
        }


        private ScriptService _ScriptService { get; set; }
        private ISnackbarService SnackBar { get; set; }

        public ScriptsPage(ScriptsViewModel viewModel, ScriptService scripts, ISnackbarService snackService)
        {
            ViewModel = viewModel;
            _ScriptService = scripts;
            DataContext = this;
            SnackBar = snackService;

            InitializeComponent();

            
        }

        private void Test(object param)
        {

        }

        private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
        {

            if (Directory.Exists(ViewModel.ScriptsFolderPath))
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    Arguments = ViewModel.ScriptsFolderPath,
                    FileName = "explorer.exe"
                };

                Process.Start(startInfo);
            }


        }

        private void PrefabFolderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (Directory.Exists(ViewModel.PrefabFolderPath))
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    Arguments = ViewModel.PrefabFolderPath,
                    FileName = "explorer.exe"
                };

                Process.Start(startInfo);
            }
        }

        private void RefreshPrefabsBtn_Click(object sender, RoutedEventArgs e)
        {
            //Refresh All Prefabs
            _ScriptService.GetExistingShips();
        }

        private void RefreshScriptsBtn_Click(object sender, RoutedEventArgs e)
        {
            //Refresh All Scripts
            _ScriptService.GetExistingScripts(SetScriptFailed);
        }

        private void SetScriptFailed(string file)
        {
            SnackBar.Show("Script List", $"Unable to load script {file}. Script needs to implement ScriptAPI", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), SnackBar.DefaultTimeOut);
        }

        private void ConfiguredScriptsListView_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {

            if (ConfiguredScriptsListView.SelectedItems.Count == 0)
                return;

            var selected = (NexusScript)ConfiguredScriptsListView.SelectedItems[0];
            log.Info($"Double Clicked: {selected.ScriptName}");

        }

        private void UpdateScriptsButton_Click(object sender, RoutedEventArgs e)
        {
            _ScriptService.PushAllScripts();
        }
    }
}
