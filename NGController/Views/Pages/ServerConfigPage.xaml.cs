using NexusAPI.Attributes;
using NexusAPI.Structures;
using NGController.Configs;
using NGController.ViewModels;
using NGController.Views.Windows;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages
{
    /// <summary>
    /// Server config page. State and actions live in <see cref="ServerConfigViewModel"/>; this file builds the
    /// game settings grid and handles view-only work (dialogs, drag-drop, key presses, the workshop description).
    /// </summary>
    public partial class ServerConfigPage : INavigableView<ServerConfigViewModel>
    {
        private readonly List<GameSettingElement> allElements = new List<GameSettingElement>();

        public ServerConfigViewModel ViewModel { get; }

        public ServerConfigPage(ServerConfigViewModel viewModel)
        {
            ViewModel = viewModel;
            DataContext = this;

            InitializeComponent();

            CreateGameConfigs();

            SelectedGroupConfigControl.Visibility = Visibility.Hidden;
        }

        private void CreateGameConfigs()
        {

            int MultiplierRow = 0;
            int PlayersRow = 0;
            int EnviromentRow = 0;
            int BlockLimitRow = 0;
            int NPCRow = 0;
            int TrashRow = 0;
            int MiscRow = 0;
            int PvPRow = 0;

            foreach (var property in typeof(GameSessionSettings).GetProperties().OrderBy(x => x.GetCustomAttribute<Display>()?.Name))
            {
                Display nameAtt = property.GetCustomAttribute<Display>();
                Category categoryAtt = property.GetCustomAttribute<Category>();
                NexusAPI.Attributes.Range rangeAtt = property.GetCustomAttribute<NexusAPI.Attributes.Range>();

                if (nameAtt == null || categoryAtt == null)
                    continue;

                //Generate boxes

                ViewModel.GameSettingBoxSuggestions.Add(nameAtt.Name);

                var label = new Label();
                label.Content = nameAtt.Name + ": ";
                label.ToolTip = nameAtt.Description;
                label.VerticalAlignment = VerticalAlignment.Center;

                var element = getElementChoice(property);
                if (element == null)
                    continue;


                var r = new RowDefinition() { Height = GridLength.Auto };

                #region grids
                if (categoryAtt.category == "Multipliers")
                {
                    MultipliersGrid.RowDefinitions.Add(r);
                    MultipliersGrid.Children.Add(label);
                    MultipliersGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, MultipliersExpander));

                    Grid.SetRow(label, MultiplierRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, MultiplierRow);
                    Grid.SetColumn(element, 1);


                    MultiplierRow++;
                }
                else if (categoryAtt.category == "Players")
                {
                    PlayersGrid.RowDefinitions.Add(r);
                    PlayersGrid.Children.Add(label);
                    PlayersGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, PlayersExpander));

                    Grid.SetRow(label, PlayersRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, PlayersRow);
                    Grid.SetColumn(element, 1);

                    PlayersRow++;

                }
                else if (categoryAtt.category == "Environment")
                {
                    EnvironmentGrid.RowDefinitions.Add(r);
                    EnvironmentGrid.Children.Add(label);
                    EnvironmentGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, EnviromentExpander));

                    Grid.SetRow(label, EnviromentRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, EnviromentRow);
                    Grid.SetColumn(element, 1);

                    EnviromentRow++;
                }
                else if (categoryAtt.category == "Block Limits")
                {
                    BlockLimitsGrid.RowDefinitions.Add(r);
                    BlockLimitsGrid.Children.Add(label);
                    BlockLimitsGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, BlockLimitsExpander));

                    Grid.SetRow(label, BlockLimitRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, BlockLimitRow);
                    Grid.SetColumn(element, 1);

                    BlockLimitRow++;
                }
                else if (categoryAtt.category == "NPCs")
                {
                    NPCGrid.RowDefinitions.Add(r);
                    NPCGrid.Children.Add(label);
                    NPCGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, NPCExpander));

                    Grid.SetRow(label, NPCRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, NPCRow);
                    Grid.SetColumn(element, 1);

                    NPCRow++;
                }
                else if (categoryAtt.category == "Trash Removal")
                {
                    TrashRemovalGrid.RowDefinitions.Add(r);
                    TrashRemovalGrid.Children.Add(label);
                    TrashRemovalGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, TrashRemovalExpander));

                    Grid.SetRow(label, TrashRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, TrashRow);
                    Grid.SetColumn(element, 1);

                    TrashRow++;
                }
                else if (categoryAtt.category == "Others")
                {
                    MiscGrid.RowDefinitions.Add(r);
                    MiscGrid.Children.Add(label);
                    MiscGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, MiscExpander));

                    Grid.SetRow(label, MiscRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, MiscRow);
                    Grid.SetColumn(element, 1);

                    MiscRow++;
                }
                else if (categoryAtt.category == "PvP")
                {
                    PvPGrid.RowDefinitions.Add(r);
                    PvPGrid.Children.Add(label);
                    PvPGrid.Children.Add(element);
                    allElements.Add(new GameSettingElement(label.Content.ToString().Trim(':'), r, PvPExpander));

                    Grid.SetRow(label, PvPRow);
                    Grid.SetColumn(label, 0);

                    Grid.SetRow(element, PvPRow);
                    Grid.SetColumn(element, 1);

                    PvPRow++;
				}	
                #endregion



            }
        }

        private UIElement getElementChoice(PropertyInfo property)
        {
            UIElement element = null;
            Binding b = new Binding($"SelectedConfigGroup.GameSettings.{property.Name}");
            b.Source = ViewModel;
            b.Mode = BindingMode.TwoWay;

            if (property.PropertyType == typeof(bool))
            {
                var checkbox = new CheckBox();
                checkbox.Margin = new Thickness(3);
                checkbox.SetBinding(CheckBox.IsCheckedProperty, b);
                element = checkbox;
            }
            else if (property.PropertyType.IsEnum)
            {
                var ComboBox = new ComboBox();
                ComboBox.Margin = new Thickness(3);
                ComboBox.ItemsSource = Enum.GetValues(property.PropertyType);
                ComboBox.SetBinding(ComboBox.SelectedValueProperty, b);

                element = ComboBox;
            }
            else if(property.Name == nameof(GameSessionSettings.BlockTypeLimits))
            {
                var button = new Wpf.Ui.Controls.Button();
                button.Content = "Edit";
                button.Click += (e, a) =>
                {
                    GameSessionSettings settings = ViewModel.SelectedConfigGroup.GameSettings;
                    var editWindow = new EditDictionaryWindow(settings.BlockTypeLimits.Dictionary);
                    editWindow.OnDataUpdated += (x) =>
                    {
                        settings.BlockTypeLimits.Dictionary = (Dictionary<string, short>)x;
                    };
                    editWindow.ShowDialog();
                };
                element = button;
            }
            else
            {
                //Anything else text fields?

                var textBox = new Wpf.Ui.Controls.TextBox();
                textBox.Margin = new Thickness(3);
                textBox.SetBinding(Wpf.Ui.Controls.TextBox.TextProperty, b);
                element = textBox;
            }


            return element;
        }

        #region Config groups

        private void ListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            SelectedGroupConfigControl.Visibility = ViewModel.SelectedConfigGroup == null ? Visibility.Hidden : Visibility.Visible;
        }

        private void GroupBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
                ViewModel.DeleteConfigGroupCommand.Execute(null);
        }

        private void ConfigGroupDuplicateMenuItem_Click(object sender, RoutedEventArgs e) => ViewModel.DuplicateConfigGroupCommand.Execute(null);

        private void ConfigGroupDeleteMenuItem_Click(object sender, RoutedEventArgs e) => ViewModel.DeleteConfigGroupCommand.Execute(null);

        private async void Grid_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
                return;

            string[] droppedFiles = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (droppedFiles.Length == 1)
                await ViewModel.ImportSandboxConfigAsync(droppedFiles[0]);
        }

        #endregion

        #region Mods

        private async void ModList_AddClick(object sender, RoutedEventArgs e)
        {
            WorkShopItemView item = await ViewModel.AddModAsync(SteamURLIDBox.Text);
            if (item == null)
                return;

            SteamURLIDBox.Text = "";
            ShowDescription(item);
        }

        private async void DataGrid_SelectedCellsChanged(object sender, SelectedCellsChangedEventArgs e)
        {
            ShowDescription(await ViewModel.SelectModAsync((ModItem)ModListGrid.SelectedItem));
        }

        private void ShowDescription(WorkShopItemView item)
        {
            WorkshopDescriptionFlow.Blocks.Clear();
            WorkshopBitImage.Source = null;
            item?.PopulateDescription(WorkshopDescriptionFlow, WorkshopBitImage);
        }

        private void ModList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
                ViewModel.DeleteModCommand.Execute(null);
        }

        private void ModListDeleteMenuItem_Click(object sender, RoutedEventArgs e) => ViewModel.DeleteModCommand.Execute(null);

        private async void ModList_BulkEditClick(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedConfigGroup == null)
                return;

            BulkEditModList view = new BulkEditModList();
            view.RichTextBoxContent = ViewModel.GetBulkModList();
            view.ShowDialog();

            if (view.saveAndUpdate)
                await ViewModel.ApplyBulkModListAsync(view.RichTextBoxContent);
        }

        #endregion

        #region Torch plugins

        private async void SelectedGroupConfigControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Raised also by selection changes in child lists; only react to tab changes.
            if (e.OriginalSource != SelectedGroupConfigControl)
                return;

            if (TorchPlugins.IsSelected && ViewModel.AvailableTorchPlugins.Count == 0)
                await ViewModel.LoadTorchPluginsAsync();
            else if (!TorchPlugins.IsSelected)
                ViewModel.ClearTorchPlugins();
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e) => ViewModel.FilterTorchPlugins(SearchPluginsTextBox.Text);

        private void ListBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
                ViewModel.DeleteTorchPluginCommand.Execute(null);
        }

        private void PluginListDeleteMenuItem_Click(object sender, RoutedEventArgs e) => ViewModel.DeleteTorchPluginCommand.Execute(null);

        #endregion

        #region Game settings search

        private void AutoSuggestBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            string searching = sender.Text;
            if (string.IsNullOrEmpty(searching))
            {
                MultipliersExpander.Visibility = Visibility.Visible;
                PlayersExpander.Visibility = Visibility.Visible;
                EnviromentExpander.Visibility = Visibility.Visible;
                BlockLimitsExpander.Visibility = Visibility.Visible;
                NPCExpander.Visibility = Visibility.Visible;
                TrashRemovalExpander.Visibility = Visibility.Visible;
                MiscExpander.Visibility = Visibility.Visible;
                PvPExpander.Visibility = Visibility.Visible;

                MultipliersExpander.IsExpanded = false;
                PlayersExpander.IsExpanded = false;
                EnviromentExpander.IsExpanded = false;
                BlockLimitsExpander.IsExpanded = false;
                NPCExpander.IsExpanded = false;
                TrashRemovalExpander.IsExpanded = false;
                MiscExpander.IsExpanded = false;
                PvPExpander.IsExpanded = false;				

                ResetGrid();
                return;
            }

            MultipliersExpander.Visibility = Visibility.Collapsed;
            PlayersExpander.Visibility = Visibility.Collapsed;
            EnviromentExpander.Visibility = Visibility.Collapsed;
            BlockLimitsExpander.Visibility = Visibility.Collapsed;
            NPCExpander.Visibility = Visibility.Collapsed;
            TrashRemovalExpander.Visibility = Visibility.Collapsed;
            MiscExpander.Visibility = Visibility.Collapsed;
            PvPExpander.Visibility = Visibility.Collapsed;

            SearchGrid(searching);



        }

        private void ResetGrid()
        {
            foreach (var element in allElements)
            {
                element.Reset();
            }
        }

        private void SearchGrid(string elementName)
        {



            foreach (var element in allElements)
            {
                if (!element.ElementName.Contains(elementName, StringComparison.OrdinalIgnoreCase))
                {
                    element.SpecifiedRow.Height = new GridLength(0);
                }
                else
                {
                    element.SpecifiedRow.Height = GridLength.Auto;
                    element.expander.Visibility = Visibility.Visible;
                    element.expander.IsExpanded = true;



                }
            }
        }

        #endregion
    }

    public class GameSettingElement
    {
        public string ElementName;

        public RowDefinition SpecifiedRow;

        public CardExpander expander;

        public GameSettingElement(string ElementName, RowDefinition GridRow, CardExpander Card)
        {
            this.ElementName = ElementName;
            this.SpecifiedRow = GridRow;
            this.expander = Card;
        }

        public void Reset()
        {
            this.SpecifiedRow.Height = GridLength.Auto;
        }


    }
}
