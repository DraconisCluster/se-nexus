using NGController.PluginAPI;
using NLog;
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages
{
    /// <summary>
    /// Interaction logic for DiscordPage.xaml
    /// </summary>
    public partial class ControllerPluginsPage : INavigableView<ViewModels.ControllerPluginsViewModel>
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        public ViewModels.ControllerPluginsViewModel ViewModel
        {
            get;
        }


        private readonly PluginLoader _plugins;

        public ControllerPluginsPage(ViewModels.ControllerPluginsViewModel viewModel, PluginLoader plugins)
        {
            _plugins = plugins;
            ViewModel = viewModel;
            DataContext = this;
            InitializeComponent();
        }

        private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
        {
            //Opens local plugins folder
            Process.Start("explorer.exe", _plugins.PluginsPath);
        }

        private void PluginsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {

                if (PluginsListBox.SelectedItem != null)
                {
                    LoadedPlugin SelectedItem = (LoadedPlugin)PluginsListBox.SelectedItem;
                    ViewModel.SelectedPlugin = SelectedItem;

                    UI_PluginWindow.Content = ViewModel.SelectedPlugin.Instance.UserControl;

                    UI_PluginWindow.Visibility = Visibility.Visible;
                    PluginUILabel.Visibility = Visibility.Visible;
                }
                else
                {
                    UI_PluginWindow.Content = null;
                    ViewModel.SelectedPlugin = null;
                    UI_PluginWindow.Visibility = Visibility.Hidden;
                    PluginUILabel.Visibility = Visibility.Hidden;
                }

            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }
        }
    }
}
