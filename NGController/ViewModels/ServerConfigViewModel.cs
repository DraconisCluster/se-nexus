using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Newtonsoft.Json;
using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using NGController.Configs;
using NGController.Services;
using NGController.Utils;
using NGController.Views.Pages;
using NLog;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using Wpf.Ui;
using Wpf.Ui.Controls;

namespace NGController.ViewModels
{
    /// <summary>
    /// Server config groups: their game settings, mod lists and Torch plugins.
    /// </summary>
    public partial class ServerConfigViewModel : ObservableObject, INavigationAware
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private const string TorchURL = "http://torchapi.com/";
        private const string TorchPluginsQuery = TorchURL + "api/plugins";

        private readonly ISnackbarService _snackbar;
        private readonly ISteamService _steamService;
        private readonly HttpClient _http;

        public BaseConfig Config { get; }

        public ServerConfigViewModel(ControllerConfigService configService, ISnackbarService snackbar, ISteamService steamService, HttpClient http)
        {
            Config = configService.MainConfigs;
            _snackbar = snackbar;
            _steamService = steamService;
            _http = http;
        }

        [ObservableProperty]
        public ServerConfigGroup _selectedConfigGroup = null;

        [ObservableProperty]
        public ModItem _selectedModItem = null;

        [ObservableProperty]
        public PluginItem _selectedTorchPlugin = null;

        [ObservableProperty]
        public ObservableCollection<PluginViewModel> _AvailableTorchPlugins = new ObservableCollection<PluginViewModel>();

        [ObservableProperty]
        public ObservableCollection<PluginViewModel> _FilteredTorchPlugins = new ObservableCollection<PluginViewModel>();

        [ObservableProperty]
        public ObservableCollection<string> _gameSettingBoxSuggestions = new ObservableCollection<string>();

        /* Workshop details of the selected (or last added) mod */

        [ObservableProperty]
        public WorkShopItemView _selectedWorkshopItem = null;

        [ObservableProperty]
        private string _workshopItemName = "Unknown";

        [ObservableProperty]
        private string _workshopItemAuthor = "N/A";

        [ObservableProperty]
        private string _workshopItemType = "N/A";

        [ObservableProperty]
        private string _workshopItemFileSize = "N/A";

        [ObservableProperty]
        private string _workshopItemPublishDate = "N/A";

        [ObservableProperty]
        private string _workshopItemUpdatedDate = "N/A";

        public IEnumerable<SectorShapeEnum> SectorEnumValues => Enum.GetValues(typeof(SectorShapeEnum)).Cast<SectorShapeEnum>();

        public void OnNavigatedFrom() { }

        public void OnNavigatedTo() { }

        partial void OnSelectedConfigGroupChanged(ServerConfigGroup value)
        {
            if (value == null)
                return;

            value.GameSettings.ParentModel = value;
            RefreshInstalledPlugins();
        }

        #region Config groups

        [RelayCommand]
        private void AddConfigGroup()
        {
            ServerConfigGroup group = new ServerConfigGroup();
            group.ID = IDGenerator.GetRandomID();
            group.GameSettings.OnlineMode = MyOnlineEnum.PUBLIC;
            group.GameSettings.GameMode = MyGameModeEnum.Survival;

            Config.ConfiguredSettings.Add(group);
        }

        [RelayCommand]
        private void DuplicateConfigGroup()
        {
            if (SelectedConfigGroup == null)
                return;

            // Deep copy through the same XML serializer the config file uses.
            ServerConfigGroup copy;
            XmlSerializer serializer = new XmlSerializer(typeof(ServerConfigGroup));
            using (MemoryStream memoryStream = new MemoryStream())
            {
                serializer.Serialize(memoryStream, SelectedConfigGroup);
                memoryStream.Seek(0, SeekOrigin.Begin);
                copy = (ServerConfigGroup)serializer.Deserialize(memoryStream);
            }

            if (copy == null)
                return;

            copy.ID = IDGenerator.GetRandomID();
            copy.GroupName += "_Copy";
            copy.GameSettings.OnlineMode = MyOnlineEnum.PUBLIC;
            copy.GameSettings.GameMode = MyGameModeEnum.Survival;

            Config.ConfiguredSettings.Add(copy);
        }

        [RelayCommand]
        private void DeleteConfigGroup()
        {
            if (SelectedConfigGroup != null)
                Config.ConfiguredSettings.Remove(SelectedConfigGroup);
        }

        /// <summary>
        /// Replaces the selected group's game settings and mods with those in a world's Sandbox.sbc.
        /// </summary>
        public async Task ImportSandboxConfigAsync(string file)
        {
            if (SelectedConfigGroup == null)
                return;

            if (Path.GetExtension(file) != ".sbc")
            {
                Log.Error("Not an SBC file");
                return;
            }

            List<string> modIds = new List<string>();
            try
            {
                XElement root = XElement.Parse(File.ReadAllText(file));
                XElement settingsElement = root.Element("Settings");
                XElement modsElement = root.Element("Mods");
                XmlSerializer serializer = new XmlSerializer(typeof(GameSessionSettings));

                SelectedConfigGroup.ConfiguredMods.Clear();

                using (XmlReader reader = settingsElement.CreateReader())
                    SelectedConfigGroup.GameSettings = (GameSessionSettings)serializer.Deserialize(reader);

                foreach (XElement item in modsElement.Elements())
                    modIds.Add(item.Element("PublishedFileId")?.Value);
            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
                return;
            }

            foreach (string id in modIds)
                await AddModAsync(id);
        }

        #endregion

        #region Mods

        /// <summary>
        /// Adds a mod by workshop ID or URL to the selected group and shows its workshop details.
        /// Returns the workshop item, or null if it was not added.
        /// </summary>
        public async Task<WorkShopItemView> AddModAsync(string text)
        {
            if (SelectedConfigGroup == null)
                return null;

            if (!WorkShopItemView.tryParseInput(text, _steamService, out WorkShopItemView item))
            {
                _snackbar.Show("Mod List", $"Unable to find mod {text}. Make sure its a valid URL or ModID.", ControlAppearance.Danger, new SymbolIcon(SymbolRegular.ErrorCircle20), _snackbar.DefaultTimeOut);
                return null;
            }

            if (SelectedConfigGroup.ConfiguredMods.Any(x => x.modID == item.modID))
            {
                _snackbar.Show("Mod List", $"Mod {text} already exists!", ControlAppearance.Caution, new SymbolIcon(SymbolRegular.ErrorCircle20), _snackbar.DefaultTimeOut);
                return null;
            }

            await item.PopulateWorkshopInfo();
            ShowWorkshopItem(item);

            ModItem mod = new ModItem();
            mod.modID = item.modID;
            mod.modName = item.name;
            mod.modURL = item.url;
            SelectedConfigGroup.ConfiguredMods.Add(mod);

            return item;
        }

        /// <summary>
        /// Loads and shows the workshop details of a configured mod. Returns null if there is none.
        /// </summary>
        public async Task<WorkShopItemView> SelectModAsync(ModItem mod)
        {
            SelectedModItem = mod;
            if (mod == null)
            {
                ShowWorkshopItem(null);
                return null;
            }

            if (!WorkShopItemView.tryParseInput(mod.modURL, _steamService, out WorkShopItemView item))
                return null;

            await item.PopulateWorkshopInfo();
            ShowWorkshopItem(item);
            return item;
        }

        private void ShowWorkshopItem(WorkShopItemView item)
        {
            SelectedWorkshopItem = item;
            WorkshopItemName = item?.name ?? "Unknown";
            WorkshopItemAuthor = item?.author ?? "N/A";
            WorkshopItemType = item?.type ?? "N/A";
            WorkshopItemFileSize = item?.filesize ?? "N/A";
            WorkshopItemPublishDate = item?.publishDate ?? "N/A";
            WorkshopItemUpdatedDate = item?.UpdatedDate ?? "N/A";
        }

        [RelayCommand]
        private void DeleteMod()
        {
            if (SelectedConfigGroup != null && SelectedModItem != null)
                SelectedConfigGroup.ConfiguredMods.Remove(SelectedModItem);
        }

        [RelayCommand]
        private void MoveModUp() => MoveSelectedMod(-1);

        [RelayCommand]
        private void MoveModDown() => MoveSelectedMod(1);

        private void MoveSelectedMod(int offset)
        {
            if (SelectedConfigGroup == null || SelectedModItem == null)
                return;

            var mods = SelectedConfigGroup.ConfiguredMods;
            int index = mods.IndexOf(SelectedModItem);
            int target = index + offset;
            if (index < 0 || target < 0 || target >= mods.Count)
                return;

            mods.Move(index, target);
        }

        /// <summary>
        /// The selected group's mods as text, one "ID-Steam" line each, for the bulk editor.
        /// </summary>
        public string GetBulkModList()
        {
            StringBuilder b = new StringBuilder();
            foreach (var mod in SelectedConfigGroup.ConfiguredMods)
                b.AppendLine($"{mod.modID}-Steam");
            return b.ToString();
        }

        /// <summary>
        /// Replaces the selected group's mods with those in bulk-editor text.
        /// </summary>
        public async Task ApplyBulkModListAsync(string text)
        {
            if (SelectedConfigGroup == null)
                return;

            SelectedConfigGroup.ConfiguredMods.Clear();
            foreach (string line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                ulong id = ParseModId(line);
                if (id != 0)
                    await AddModAsync(id.ToString());
            }
        }

        // "123456-Steam" -> 123456; 0 if the line has no ID.
        private static ulong ParseModId(string text)
        {
            int hyphenIndex = text.IndexOf('-');
            if (hyphenIndex >= 0)
                text = text.Substring(0, hyphenIndex);

            return ulong.TryParse(text, out ulong result) ? result : 0;
        }

        #endregion

        #region Torch plugins

        public async Task LoadTorchPluginsAsync()
        {
            PluginResponse response = await QueryTorchPluginsAsync();
            if (response == null)
                return;

            AvailableTorchPlugins.Clear();
            foreach (PluginViewModel plugin in response.Plugins.OrderBy(x => x.Name))
            {
                plugin.Description = string.Empty;

                var bi = new BitmapImage();
                bi.BeginInit();
                bi.UriSource = new Uri($"{TorchURL}{plugin.Icon}");
                bi.EndInit();
                plugin.Img = bi;

                AvailableTorchPlugins.Add(plugin);
            }

            RefreshInstalledPlugins();
            FilterTorchPlugins(null);
        }

        private async Task<PluginResponse> QueryTorchPluginsAsync()
        {
            try
            {
                HttpResponseMessage h = await _http.GetAsync(TorchPluginsQuery);
                if (!h.IsSuccessStatusCode)
                {
                    Log.Error($"Plugin query returned response {h.StatusCode}");
                    return null;
                }

                return JsonConvert.DeserializeObject<PluginResponse>(await h.Content.ReadAsStringAsync());
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to deserialize plugin query response!");
                return null;
            }
        }

        /// <summary>
        /// Drops the plugin list (it is queried again when the plugins tab is next opened).
        /// </summary>
        public void ClearTorchPlugins()
        {
            AvailableTorchPlugins = new ObservableCollection<PluginViewModel>();
            FilteredTorchPlugins = new ObservableCollection<PluginViewModel>();
        }

        /// <summary>
        /// Shows the available plugins whose name contains the search text (all of them when it is empty).
        /// </summary>
        public void FilterTorchPlugins(string search)
        {
            FilteredTorchPlugins.Clear();
            foreach (PluginViewModel plugin in AvailableTorchPlugins)
            {
                if (string.IsNullOrEmpty(search) || plugin.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                    FilteredTorchPlugins.Add(plugin);
            }
        }

        [RelayCommand]
        private void AddTorchPlugins(IList selected)
        {
            if (selected == null || selected.Count == 0 || SelectedConfigGroup == null)
                return;

            foreach (PluginViewModel plugin in selected.Cast<PluginViewModel>().ToList())
            {
                if (SelectedConfigGroup.SelectedTorchPlugins.Any(x => x.PluginGUID == plugin.ID))
                    continue;

                PluginItem item = new PluginItem();
                item.PluginGUID = plugin.ID;
                item.PluginName = plugin.Name;
                SelectedConfigGroup.SelectedTorchPlugins.Add(item);
            }

            selected.Clear();
        }

        [RelayCommand]
        private void DeleteTorchPlugin()
        {
            if (SelectedConfigGroup != null && SelectedTorchPlugin != null)
                SelectedConfigGroup.SelectedTorchPlugins.Remove(SelectedTorchPlugin);
        }

        // Marks the available plugins that the selected group already uses.
        private void RefreshInstalledPlugins()
        {
            foreach (var plugin in AvailableTorchPlugins)
                plugin.Installed = SelectedConfigGroup != null && SelectedConfigGroup.SelectedTorchPlugins.Any(x => x.PluginGUID == plugin.ID);
        }

        #endregion
    }

    /// <summary>
    /// The torchapi.com plugin list response.
    /// </summary>
    public class PluginResponse : SharedViewModel
    {
        public PluginViewModel[] Plugins;
        public int Count;
    }

    /// <summary>
    /// A plugin listed by torchapi.com.
    /// </summary>
    public partial class PluginViewModel : ObservableObject
    {
        [ObservableProperty]
        public Guid _ID;

        [ObservableProperty]
        public string _Name;

        [ObservableProperty]
        public string _Author;

        [JsonIgnore]
        [ObservableProperty]
        public string _Description;

        [ObservableProperty]
        public string _LatestVersion;

        [ObservableProperty]
        public bool _Installed;

        [ObservableProperty]
        public string _Icon;

        [ObservableProperty]
        public int _Downloads;

        [JsonIgnore]
        [ObservableProperty]
        public BitmapImage _img;
    }
}
