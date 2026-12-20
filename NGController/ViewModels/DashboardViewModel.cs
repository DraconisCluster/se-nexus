using CommunityToolkit.Mvvm.ComponentModel;
using NGController.SyncComponents;
using System.Collections.ObjectModel;
using Wpf.Ui.Controls;
using NGController.Models;


namespace NGController.ViewModels
{
    public partial class DashboardViewModel : ObservableObject, INavigationAware
    {

        public DashboardViewModel(OnlineServerSync onlineServerSync)
        {
            OnlineServers = onlineServerSync.onlineServers;
        }

        // The list kept up to date by OnlineServerSync.
        public ObservableCollection<OnlineServerModel> OnlineServers { get; }



        [ObservableProperty]
        private int _counter = 0;


        
 

        public void OnNavigatedTo()
        {
        }

        public void OnNavigatedFrom()
        {
        }

    }
}
