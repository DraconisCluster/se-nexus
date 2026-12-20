using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using NGController.Configs;
using NGController.ViewModels.NexusSetup;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;
using Wpf.Ui.Controls;
using TextBox = System.Windows.Controls.TextBox;

namespace NGController.Views.Pages.NexusSetup
{
    /// <summary>
    /// Interaction logic for ClusterSetup.xaml
    /// </summary>
    public partial class SectorSetupPage : INavigableView<SectorSetupViewModel>
    {
        public SectorSetupViewModel ViewModel { get; }

        public SectorSetupPage(SectorSetupViewModel viewModel)
        {
            this.ViewModel = viewModel;
            this.DataContext = this;
            InitializeComponent();
        }


        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {


            if (SectorShapeBox.SelectedItem == null)
            {
                SphereConfigs.Visibility = System.Windows.Visibility.Hidden;
                CuboidConfigs.Visibility = System.Windows.Visibility.Hidden;
                TorusConfigs.Visibility = System.Windows.Visibility.Hidden;
            }
            else
            {
                SectorShapeEnum shape = (SectorShapeEnum)SectorShapeBox.SelectedItem;

                switch (shape)
                {
                    case SectorShapeEnum.Sphere:
                        SphereConfigs.Visibility = System.Windows.Visibility.Visible;
                        CuboidConfigs.Visibility = System.Windows.Visibility.Hidden;
                        TorusConfigs.Visibility = System.Windows.Visibility.Hidden;
                        break;


                    case SectorShapeEnum.Cuboid:
                        SphereConfigs.Visibility = System.Windows.Visibility.Hidden;
                        CuboidConfigs.Visibility = System.Windows.Visibility.Visible;
                        TorusConfigs.Visibility = System.Windows.Visibility.Hidden;
                        break;

                    case SectorShapeEnum.Torus:
                        SphereConfigs.Visibility = System.Windows.Visibility.Hidden;
                        CuboidConfigs.Visibility = System.Windows.Visibility.Hidden;
                        TorusConfigs.Visibility = System.Windows.Visibility.Visible;
                        break;


                    default:
                        SphereConfigs.Visibility = System.Windows.Visibility.Hidden;
                        CuboidConfigs.Visibility = System.Windows.Visibility.Hidden;
                        TorusConfigs.Visibility = System.Windows.Visibility.Hidden;
                        break;


                }



            }
        }

        private void RingRadiusInput_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            TextBox textBox = sender as TextBox;
            if (!float.TryParse(textBox.Text + e.Text, out float result))
            {
                e.Handled = true; // Prevents non-numeric input
            }
            else
            {
                // Set your maximum value here
                float maxValue = ViewModel.SelectedSector.RadiusKM;
                if (result > maxValue)
                {
                    e.Handled = true; // Prevents input exceeding maximum value
                }
            }
        }

        private void AddNewSector_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            System.Collections.ObjectModel.ObservableCollection<Sector> configuredSectors = ViewModel.Config.ConfiguredSectors;
            Sector sector = new Sector();
            if (configuredSectors.Count > 0)
            {
                ushort max = configuredSectors.Max(x => x.SectorID);
                if (max < ushort.MaxValue)
                    sector.SectorID = (ushort)(max + 1);
            }
            else
            {
                sector.SectorID = 1;
            }
            configuredSectors.Add(sector);
            ViewModel.Config.RefreshModel();
        }

        private void DeleteSector_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if (ViewModel.SelectedSector == null)
                return;

            ViewModel.Config.ConfiguredSectors.Remove(ViewModel.SelectedSector);
        }

        private void SectorConfigGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SectorDataGrid.SelectedItems.Count == 0)
            {
                SectorConfigGrid.Visibility = System.Windows.Visibility.Hidden;
            }
            else
            {
                SectorConfigGrid.Visibility = System.Windows.Visibility.Visible;
                ViewModel.SelectedSector = (Sector)SectorDataGrid.SelectedItem;

                SerializableColor sectorColor = ViewModel.SelectedSector.SectorBoundaryColor;
                borderColorPicker.ColorChanged -= OnColorChanged;
                borderColorPicker.SelectedColor = Color.FromArgb(sectorColor.A, sectorColor.R, sectorColor.G, sectorColor.B);
                borderColorPicker.ColorChanged += OnColorChanged;
            }
        }

        private void OnColorChanged(object sender, System.Windows.RoutedEventArgs e)
        {
            if (ViewModel.SelectedSector == null)
                return;

            Color value = borderColorPicker.SelectedColor;
            ViewModel.SelectedSector.SectorBoundaryColor = new NexusAPI.Structures.SerializableColor(value.R, value.G, value.B, value.A);
        }
    }
}
