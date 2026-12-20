using System;
using AutoUpdaterDotNET;
using NLog;
using Newtonsoft.Json;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NGController.Views.Windows;
using NGController.ViewModels;
using System.Collections.Generic;
using System.Diagnostics;

namespace NGController.Services
{
    /// <summary>
    /// Checks the Nexus update server for a newer controller and offers to install it.
    /// </summary>
    public class AutoUpdateService
    {
        private static readonly Logger log = LogManager.GetCurrentClassLogger();
        private const string UpdateServer = "https://api.se-nexus.net/api/";
        private readonly HttpClient _httpClient;

        // Shown in the loading window while the update check runs.
        private readonly List<string> loadingMessages = new List<string>
        {
                "Welding blocks together...",
                "Refueling thrusters...",
                "Charging jump drives...",
                "Mining asteroids for resources...",
                "Recalibrating gravity generators...",
                "Aligning solar panels...",
                "Feeding space hamsters...",
                "Pressurizing airlocks...",
                "Deploying space drones...",
                "Cleaning up space debris...",
                "Greasing the gyroscopes...",
                "Tuning hydrogen engines...",
                "Avoiding rogue meteors...",
                "Mapping unknown sectors...",
                "Constructing epic space battles..."
        };

        public AutoUpdateService(HttpClient client)
        {
            _httpClient = client;
        }

        /// <summary>
        /// Returns false when the update server could not be reached. The controller keeps running either way.
        /// </summary>
        internal async Task<bool> CheckForUpdates()
        {
            string updatecheckURL = $"{UpdateServer}updatecheck?version={NexusService.Version}";

            using CancellationTokenSource token = new CancellationTokenSource(TimeSpan.FromSeconds(12));

            LoadingWindow LoadingWin = new LoadingWindow("Checking for Updates", loadingMessages);
            LoadingWin.Topmost = true;
            LoadingWin.Show();

            UpdateInfoEventArgs updateInfo;
            try
            {
                string jsonResponse = await _httpClient.GetStringAsync(updatecheckURL, token.Token);
                updateInfo = ParseUpdateInfo(jsonResponse);
            }
            catch (Exception ex)
            {
                log.Warn(ex, "Could not check for updates");
                LoadingWin.Close();
                return false;
            }

            AutoUpdater.ClearAppDirectory = true;
            AutoUpdater.LetUserSelectRemindLater = true;
            AutoUpdater.InstalledVersion = NexusService.Version;

            Version latestVer = new Version(updateInfo.CurrentVersion);
            if (latestVer > NexusService.Version)
            {
                UpdateWindowViewModel model = new UpdateWindowViewModel();
                model.InstalledVersion = NexusService.Version;
                model.LatestVersion = latestVer;
                LoadingWin.Hide();
                UpdateWindow newWindow = new UpdateWindow(model);
                newWindow.Topmost = true;
                newWindow.ShowDialog();

                if (model.InstallUpdateResponse && AutoUpdater.DownloadUpdate(updateInfo))
                    Process.GetCurrentProcess().Kill();
            }

            LoadingWin.Close();
            return true;
        }

        private static UpdateInfoEventArgs ParseUpdateInfo(string remoteData)
        {
            dynamic json = JsonConvert.DeserializeObject(remoteData);
            UpdateInfoEventArgs updateInfo = new UpdateInfoEventArgs
            {
                CurrentVersion = json.version,
                ChangelogURL = json.changelog,
                DownloadURL = json.url,
                IsUpdateAvailable = true,
                InstalledVersion = NexusService.Version,

                Mandatory = new Mandatory
                {
                    Value = false,
                    UpdateMode = Mode.ForcedDownload,
                    MinimumVersion = "1.0.0.0.0"
                },
            };

            log.Info($"Received update response: {updateInfo.CurrentVersion}");
            updateInfo.DownloadURL += $"?version={NexusService.Version}";

            return updateInfo;
        }
    }
}
