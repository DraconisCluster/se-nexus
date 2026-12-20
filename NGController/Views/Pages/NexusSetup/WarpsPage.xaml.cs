using NexusAPI.ConfigAPI;
using NexusAPI.Messages;
using NGController.ViewModels.NexusSetup;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.NexusSetup
{
    /// <summary>
    /// Interaction logic for WarpsPage.xaml
    /// </summary>
    public partial class WarpsPage : INavigableView<WarpsViewModel>
    {
        public WarpsViewModel ViewModel { get; }

        public WarpsPage(WarpsViewModel viewModel)
        {
            this.ViewModel = viewModel;
            this.DataContext = this;
            InitializeComponent();
        }

        private void WarpView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (WarpSettingsBox == null)
                return;

            if (WarpView.SelectedItem == null)
            {
                WarpSettingsBox.Visibility = Visibility.Hidden;
            }
            else
            {
                WarpSettingsBox.Visibility = Visibility.Visible;
                ViewModel.SelectedWarp = WarpView.SelectedItem as WarpData;
            }
        }

        private void NewWarp_Click(object sender, RoutedEventArgs e)
        {
            var newWarp = new WarpData
            {
                WarpID = Guid.NewGuid().ToString(),
                WarpName = "New Warp",
                CreatedTicks = DateTime.UtcNow.Ticks,
                LastModifiedTicks = DateTime.UtcNow.Ticks,
                CreatedBy = Environment.UserName,
                IsEnabled = true
            };
            ViewModel.Config.ConfiguredWarps.Add(newWarp);
        }

        private void DeleteWarp_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedWarp == null)
                return;

            ViewModel.Config.ConfiguredWarps.Remove(ViewModel.SelectedWarp);
        }

        private void WarpView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ViewModel.SelectedWarp == null)
                return;
        }

        private void EditNameBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (ViewModel.SelectedWarp == null)
                return;

            if (e.Key == Key.Enter)
            {
                (sender as System.Windows.Controls.TextBox)?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            }
        }

        private void UpdateWarps_Click(object sender, RoutedEventArgs e)
        {
            WarpMessage msg = new WarpMessage
            {
                AllWarps = ViewModel.Config.ConfiguredWarps.ToArray(),
                ActionType = "sync"
            };
            msg.Publish(NexusAPI.Structures.MessageType.WarpMessage);
            UpdateMsg.Text = "Warps synced to all servers!";
        }
    }
}
