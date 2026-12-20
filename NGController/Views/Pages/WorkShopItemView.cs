using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;
using NGController.Services;

namespace NGController.Views.Pages
{
    public class WorkShopItemView : INotifyPropertyChanged
    {
        const string WorkshopURL = "https://steamcommunity.com/workshop/filedetails/?id=";
        static readonly Uri WorkshopURI = new Uri(WorkshopURL);
        private static Regex regex = new Regex(@"\d+");  // Match one or more digits
        private readonly ISteamService _steamService;

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private string _url;
        public string url 
        { 
            get => _url; 
            set { if (_url != value) { _url = value; OnPropertyChanged(); } }
        }

        private string _imageURL;
        public string imageURL 
        { 
            get => _imageURL; 
            set { if (_imageURL != value) { _imageURL = value; OnPropertyChanged(); } }
        }

        private string _author = "N/A";
        public string author 
        { 
            get => _author; 
            set 
            { 
                if (_author != value) 
                { 
                    System.Diagnostics.Debug.WriteLine($"WorkShopItemView.author setter called: {_author} -> {value}");
                    _author = value; 
                    OnPropertyChanged(); 
                } 
            }
        }

        private string _type = "N/A";
        public string type 
        { 
            get => _type; 
            set 
            { 
                if (_type != value) 
                { 
                    System.Diagnostics.Debug.WriteLine($"WorkShopItemView.type setter called: {_type} -> {value}");
                    _type = value; 
                    OnPropertyChanged(); 
                } 
            }
        }

        private string _filesize = "N/A";
        public string filesize 
        { 
            get => _filesize; 
            set 
            { 
                if (_filesize != value) 
                { 
                    System.Diagnostics.Debug.WriteLine($"WorkShopItemView.filesize setter called: {_filesize} -> {value}");
                    _filesize = value; 
                    OnPropertyChanged(); 
                } 
            }
        }

        private string _publishDate = "N/A";
        public string publishDate 
        { 
            get => _publishDate; 
            set 
            { 
                if (_publishDate != value) 
                { 
                    System.Diagnostics.Debug.WriteLine($"WorkShopItemView.publishDate setter called: {_publishDate} -> {value}");
                    _publishDate = value; 
                    OnPropertyChanged(); 
                } 
            }
        }

        private string _updatedDate = "N/A";
        public string UpdatedDate 
        { 
            get => _updatedDate; 
            set 
            { 
                if (_updatedDate != value) 
                { 
                    System.Diagnostics.Debug.WriteLine($"WorkShopItemView.UpdatedDate setter called: {_updatedDate} -> {value}");
                    _updatedDate = value; 
                    OnPropertyChanged(); 
                } 
            }
        }

        private string _name = "Unknown";
        public string name 
        { 
            get => _name; 
            set { if (_name != value) { _name = value; OnPropertyChanged(); } }
        }

        public ulong modID { get; set; }

        private List<Block> blocks = new List<Block>();

        private BitmapImage _image;
        public BitmapImage image 
        { 
            get => _image; 
            set { if (_image != value) { _image = value; OnPropertyChanged(); } }
        }






        public WorkShopItemView(string url, ulong id, ISteamService steamService)
        {
            this.url = url;
            this.modID = id;
            this._steamService = steamService;

            Match match = regex.Match(url);

            if (match.Success)
            {
                ulong number = ulong.Parse(match.Value);
            }
        }


        public static bool tryParseInput(string input, ISteamService steamService, out WorkShopItemView item)
        {
            item = null;

            string url;
            ulong workshopId;

            if (ulong.TryParse(input, out ulong value))
            {
                //MOD ID - Convert into workshop URL
                url = $"{WorkshopURL}{value}";
                workshopId = value;
            }
            else
            {
                if (!Uri.TryCreate(input, UriKind.Absolute, out Uri inputUri) || inputUri.Host != WorkshopURI.Host || string.IsNullOrEmpty(inputUri.Query))
                    return false;

                url = inputUri.ToString();

                Match match = regex.Match(url);
                if (!match.Success)
                    return false;

                workshopId = ulong.Parse(match.Value);
                if (workshopId == 0)
                    return false;
            }

            item = new WorkShopItemView(url, workshopId, steamService);
            return true;
        }

        public void PopulateDescription(FlowDocument doc, System.Windows.Controls.Image img)
        {
            doc.Blocks.Clear();
            foreach (Block text in blocks)
                doc.Blocks.Add(text);
            img.Source = image;
        }


        public async Task PopulateWorkshopInfo()
        {
            if (_steamService == null)
            {
                System.Diagnostics.Debug.WriteLine("Steam service is null, cannot populate workshop info");
                return;
            }

            try
            {
                var steamDetails = await _steamService.GetPublishedFileDetailsAsync(modID.ToString());

                if (steamDetails == null)
                {
                    System.Diagnostics.Debug.WriteLine($"Steam API returned null for mod ID: {modID}");
                    return;
                }

                if (steamDetails.Result != 1)
                {
                    System.Diagnostics.Debug.WriteLine($"Steam API returned error result: {steamDetails.Result} for mod ID: {modID}");
                    return;
                }

                // Map Steam API response to WorkShopItemView properties
                name = steamDetails.Title ?? string.Empty;
                filesize = FormatFileSize(steamDetails.FileSize);
                author = steamDetails.Creator ?? string.Empty;
                publishDate = UnixTimestampToDateTime(steamDetails.TimeCreated);
                UpdatedDate = UnixTimestampToDateTime(steamDetails.TimeUpdated);

                // Extract tags as comma-separated string
                if (steamDetails.Tags != null && steamDetails.Tags.Any())
                {
                    type = string.Join(", ", steamDetails.Tags.Select(t => t.Tag));
                }
                else
                {
                    type = "N/A";
                }

                System.Diagnostics.Debug.WriteLine($"Successfully populated workshop info: Title={name}, Author={author}, Type={type}, FileSize={filesize}, Posted={publishDate}, Updated={UpdatedDate}");

                // Load preview image
                if (!string.IsNullOrEmpty(steamDetails.PreviewUrl))
                {
                    try
                    {
                        BitmapImage bi = new BitmapImage();
                        bi.BeginInit();
                        bi.UriSource = new Uri(steamDetails.PreviewUrl);
                        bi.CacheOption = BitmapCacheOption.OnLoad;
                        bi.EndInit();
                        image = bi;
                        System.Diagnostics.Debug.WriteLine($"Successfully loaded preview image from {steamDetails.PreviewUrl}");
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to load preview image: {ex.Message}");
                    }
                }

                // Parse description into blocks
                if (!string.IsNullOrEmpty(steamDetails.Description))
                {
                    string[] descLines = steamDetails.Description.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                    foreach (string line in descLines)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            blocks.Add(new Paragraph(new Run(line)));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error populating workshop info from Steam API: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private string FormatFileSize(string fileSizeStr)
        {
            if (string.IsNullOrEmpty(fileSizeStr) || !long.TryParse(fileSizeStr, out long bytes))
                return "N/A";

            string[] sizes = { "B", "KB", "MB", "GB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }

        private string UnixTimestampToDateTime(long unixTimestamp)
        {
            try
            {
                var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
                dateTime = dateTime.AddSeconds(unixTimestamp).ToLocalTime();
                return dateTime.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch
            {
                return "N/A";
            }
        }
    }
}
