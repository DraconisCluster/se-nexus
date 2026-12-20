using NGController.ViewModels;
using System.Windows;
using Wpf.Ui.Controls;

namespace NGController.Views.Windows
{
    /// <summary>
    /// Interaction logic for UpdateWindow.xaml
    /// </summary>
    public partial class UpdateWindow : FluentWindow
    {
        public UpdateWindowViewModel ViewModel { get; }

        public UpdateWindow(UpdateWindowViewModel model)
        {
            this.ViewModel = model; 
            this.DataContext = this;
            InitializeComponent();
            
        }

        private void InstallNow_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.InstallUpdateResponse = true;
            this.Close();
        }

        private void InstallLater_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.InstallUpdateResponse = false;
            this.Close();
        }
    }
}
