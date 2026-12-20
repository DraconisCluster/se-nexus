using NGController.Configs;
using NGController.ViewModels.NexusSetup;
using System.Linq;
using System.Windows.Controls;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages.NexusSetup
{
    /// <summary>
    /// Interaction logic for ClusterSetup.xaml
    /// </summary>
    public partial class ClusterSetupPage : INavigableView<ClusterSetupViewModel>
    {
        public ClusterSetupViewModel ViewModel { get; }



        public ClusterSetupPage(ClusterSetupViewModel viewModel)
        {


            this.ViewModel = viewModel;
            this.DataContext = this;
            InitializeComponent();
        }

        private void AddNewCluster_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            System.Collections.ObjectModel.ObservableCollection<Cluster> configuredClusters = ViewModel.Config.ConfiguredClusters;
            Cluster cluster = new Cluster();
            if (configuredClusters.Count > 0)
            {
                byte max = configuredClusters.Max(x => x.ClusterID);
                if (max < byte.MaxValue)
                    cluster.ClusterID = (byte)(max + 1);
            }
            else
            {
                cluster.ClusterID = 1;
            }
            configuredClusters.Add(cluster);
            ViewModel.Config.RefreshModel();
        }

        private void DeleteCluster_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (ViewModel.SelectedCluster == null)
                return;

            ViewModel.Config.ConfiguredClusters.Remove(ViewModel.SelectedCluster);
        }

        private void ClusterSetup_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ViewModel.SelectedCluster = (Cluster)ClusterConfigGrid.SelectedItem;
        }



    }
}
