using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using NexusAPI.Messages;
using NexusAPI.Utilities;
using NGController.Services;
using NGController.SQL;
using NGController.SQL.Tables;
using NLog;
using ProtoBuf;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Wpf.Ui;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace NGController.Views.Pages
{
    /// <summary>
    /// Interaction logic for SettingsPage.xaml
    /// </summary>
    public partial class SettingsPage : INavigableView<ViewModels.SettingsViewModel>
    {
        private static Logger Log = LogManager.GetCurrentClassLogger();

        public ViewModels.SettingsViewModel ViewModel
        {
            get;
        }

        public ControllerSQLService SQLService { get; }
        private ISnackbarService SnackBar { get; set; }
        private readonly AutoUpdateService updater;

        public SettingsPage(ViewModels.SettingsViewModel viewModel, ControllerSQLService database, ISnackbarService snackService, AutoUpdateService updater)
        {
            this.updater = updater;
            ViewModel = viewModel;
            SQLService = database;
            DataContext = this;
            SnackBar = snackService;


            InitializeComponent();
            SQLPasswordBox.Password = viewModel.Config.SQLPassword.ToString();
        }

        private async void Button_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            try
            {
                SetStatus("", ControlAppearance.Transparent);
                ConnectionTestBTN.IsEnabled = false;

                Log.Info("Testing SQL connection!");

                
                bool success = await SQLService.StartService();
                if (success)
                {
                    SetStatus("Successful", ControlAppearance.Success);
                }
                else
                {
                    SetStatus("Failure", ControlAppearance.Caution);
                }

            }catch(Exception ex)
            {
                SetStatus("Connection Error (Logs)", ControlAppearance.Danger);
                Log.Fatal(ex);
            }
            finally
            {
                ConnectionTestBTN.IsEnabled = true;
            }
        }

        private void SetStatus(string content, ControlAppearance appear)
        {
            if (Thread.CurrentThread != Dispatcher.Thread)
                Dispatcher.CurrentDispatcher.Invoke(() => SetStatus(content, appear));

            SQLConnectionFeedback.Content = content;
            SQLConnectionFeedback.Appearance = appear;
            
            

        }

        [RelayCommand]
        private void OnChangeTheme(string parameter)
        {
            switch (parameter)
            {
                case "theme_light":
                    if (ViewModel.CurrentTheme == ApplicationTheme.Light)
                        break;

                    ApplicationThemeManager.Apply(ApplicationTheme.Light);
                    ViewModel.CurrentTheme = ApplicationTheme.Light;

                    break;

                default:
                    if (ViewModel.CurrentTheme == ApplicationTheme.Dark)
                        break;

                    ApplicationThemeManager.Apply(ApplicationTheme.Dark);
                    ViewModel.CurrentTheme = ApplicationTheme.Dark;

                    break;
            }
        }

        private void SQLPasswordBox_PasswordChanged(object sender, System.Windows.RoutedEventArgs e)
        {
            ViewModel.Config.SQLPassword = SQLPasswordBox.Password;
        }

        private void GenerateEncryptionKey_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            try
            {
                Guid newKey = Guid.NewGuid();
                ViewModel.Config.NetworkEncryptionKey = newKey.ToString();
                SnackBar.Show("Encryption Key", $"New encryption key generated. Remember to update torch servers with the same key!", ControlAppearance.Success, new SymbolIcon(SymbolRegular.CheckmarkCircle20), TimeSpan.FromSeconds(5));
                Log.Info($"Generated new network encryption key: {newKey}");
            }
            catch (Exception ex)
            {
                SnackBar.Show("Encryption Key", $"Failed to generate key: {ex.Message}", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), SnackBar.DefaultTimeOut);
                Log.Error(ex);
            }
        }

        private async void CheckForUpdatesButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            await updater.CheckForUpdates();
        }

        private async void ImportV2Data_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            if(ViewModel.NexusImportCluster == null)
            {
                SnackBar.Show("Import PlayerData", $"Cluster not selected", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), SnackBar.DefaultTimeOut);
                return;
            }

            OpenFolderDialog folderDialog = new OpenFolderDialog
            {
                Title = "Open the PlayerData folder"
            };

            if (folderDialog.ShowDialog() == true)
            {
                string folderName = folderDialog.FolderName;
                if (!Directory.Exists(folderName))
                {
                    SnackBar.Show("Import PlayerData", $"Not a valid folder", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), SnackBar.DefaultTimeOut);
                    return;
                }

                try
                {
                    await LoadV2PlayerData(folderName, ViewModel.NexusImportCluster.ClusterID);
                }
                catch (Exception ex)
                {
                    SnackBar.Show("Error", "Unable to import player data", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), SnackBar.DefaultTimeOut);
                    Log.Error("Unable to import player data:" + ex, ex);
                }
            }
        }

        private async Task LoadV2PlayerData(string folder, byte clusterId)
        {
            if (!SQLService.TryOpenConnection(out SqlConnection sql))
                return;

            Stopwatch sw = Stopwatch.StartNew();

            using (sql)
            {
                Log.Info("Reading existing players before importing...");

                HashSet<ulong> existingPlayers = new HashSet<ulong>(sql.IdentityTables.Select(x => x.SteamID));

                Log.Info("Reading v2 player data...");

                IEnumerable<string> files = Directory.EnumerateFiles(folder, "*.dat", SearchOption.TopDirectoryOnly);
                List<IdentityTable> addedPlayers = new List<IdentityTable>();
                Dictionary<ulong, PlayerMetadataMessage> updatedPlayers = new Dictionary<ulong, PlayerMetadataMessage>();
                foreach (string file in files)
                {
                    using (FileStream fs = File.OpenRead(file))
                    {
                        PlayerDataSyncMessage player = Serializer.Deserialize<PlayerDataSyncMessage>(fs);
                        if (existingPlayers.Contains(player.SteamID))
                            updatedPlayers[player.SteamID] = player.GetPlayerDataMessage(clusterId);
                        else
                            addedPlayers.Add(player.ConvertToIdentity(clusterId));
                    }
                }

                Log.Info("Adding player data to database...");

                if (addedPlayers.Count > 0)
                    await sql.IdentityTables.AddRangeAsync(addedPlayers);

                foreach (var kv in updatedPlayers)
                {
                    IdentityTable existingPlayer = await sql.IdentityTables.FindAsync(kv.Key);

                    SQLPlayerData existingData;
                    if (existingPlayer.PlayerData == null)
                        existingData = new SQLPlayerData();
                    else
                        existingData = NetUtils.Deserialize<SQLPlayerData>(existingPlayer.PlayerData);

                    existingData.SetData(kv.Value.GetBinarySQLData());
                    existingPlayer.PlayerData = NetUtils.Serialize(existingData);
                }

                await sql.SaveChangesAsync();

                Log.Info($"Added {addedPlayers.Count} players and updated {updatedPlayers.Count} players in {sw.ElapsedMilliseconds}ms");
            }

            SnackBar.Show("Import PlayerData", "Success!", ControlAppearance.Success, new SymbolIcon(SymbolRegular.Checkmark20), SnackBar.DefaultTimeOut);
        }

        [ProtoContract]
        private class PlayerDataSyncMessage
        {
            [ProtoMember(1)]
            public long IdentityId;

            [ProtoMember(2)]
            public ulong SteamID;

            [ProtoMember(3)]
            public byte[] SavedGPSCollection;

            [ProtoMember(4)]
            public byte[] BuildColorSlots;

            [ProtoMember(5)]
            public string BuildArmorSkin;

            [ProtoMember(6)]
            public byte[] SelectedBuildColor;

            [ProtoMember(7)]
            public int SelectedBuildColorSlot;

            [ProtoMember(8)]
            public byte[] ToolBar;


            public PlayerDataSyncMessage() { }

            public IdentityTable ConvertToIdentity(byte clusterId)
            {
                IdentityTable result = new IdentityTable
                {
                    SteamID = SteamID,
                    IdentityId = Convert.ToInt64(SteamID + 100000000000000000),
                    DisplayName = "Unknown",
                };
                SQLPlayerData playerData = new SQLPlayerData();
                playerData.Server.Add(GetPlayerDataMessage(clusterId).GetBinarySQLData());
                result.PlayerData = NetUtils.Serialize(playerData);
                return result;
            }

            public PlayerMetadataMessage GetPlayerDataMessage(byte clusterId)
            {
                return new PlayerMetadataMessage()
                {
                    OnCluster = clusterId,
                    IdentityId = Convert.ToInt64(SteamID + 100000000000000000),
                    SteamID = SteamID,
                    SavedGPSCollection = SavedGPSCollection,
                    BuildColorSlots = BuildColorSlots,
                    BuildArmorSkin = BuildArmorSkin,
                    SelectedBuildColor = SelectedBuildColor,
                    SelectedBuildColorSlot = SelectedBuildColorSlot,
                    ToolBar = ToolBar,
                };
            }
        }
    }
}