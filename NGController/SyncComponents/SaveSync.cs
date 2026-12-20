using NexusAPI.Networking;
using NexusAPI.Structures;
using NGController.Services;
using System;
using System.IO;
using System.Timers;
using NexusAPI.Utilities;
using NLog;
using System.Threading.Tasks;
using NexusAPI.Messages;
using System.Threading;
using System.IO.Compression;
using NGController.Utils;

namespace NGController.SyncComponents
{
    public class SaveSync : ControllerServiceAPI
    {
        private static readonly TimeSpan CurrentSaveTimeout = TimeSpan.FromMilliseconds(100);

        private static Logger log = LogManager.GetCurrentClassLogger();

        public string SaveFolder { get; private set; }
        public string SaveFolderBackups { get; private set; }

        public string FilePath { get; private set; }

        public static byte[] LatestSave { get; private set; } = null;
        public bool NeedsBackup = false;

        /// <summary>Size in bytes of the latest save as held in memory (compressed or not, as received).</summary>
        public uint SandboxSize => (uint)(LatestSave?.Length ?? 0);

        /// <summary>Raised with the new <see cref="SandboxSize"/> whenever the latest save changes. May fire on any thread.</summary>
        public event Action<uint> SandboxSizeChanged;

        private readonly System.Timers.Timer backupSaveTimer;
        private readonly System.Threading.Timer currentSaveTimer;
        private CancellationTokenSource currentSaveCancelToken = new CancellationTokenSource();
        private readonly object currentSaveLock = new object();
        private readonly ControllerConfigService configs;
        private readonly OnlineServerSync onlineServers;

        public SaveSync(ControllerConfigService configs, OnlineServerSync onlineServers)
        {
            this.configs = configs;
            this.onlineServers = onlineServers;

            currentSaveTimer = new System.Threading.Timer(OnCurrentSaveTimer);

            LatestSave = null;
            backupSaveTimer = new System.Timers.Timer(TimeSpan.FromMinutes(configs.MainConfigs.BackupSaveTimeIntervalMin));
            backupSaveTimer.Elapsed += SaveTimer_Elapsed;
            backupSaveTimer.AutoReset = false;

            SaveFolder = Path.Combine(ControllerConfigService.ApplicationLocation, "WorldSaves");
            FilePath = Path.Combine(SaveFolder, "sandbox.sbc");

            Directory.CreateDirectory(SaveFolder);


            if (File.Exists(FilePath))
            {
                LatestSave = File.ReadAllBytes(FilePath).Compress();
                SandboxSizeChanged?.Invoke((uint)LatestSave.Length);
            }
            else
            {
                log.Warn("GAME SAVE DOESNT EXSIST! IS THIS A NEW CONTROLLER? (YES = IGNORE, NO = YOU WIPED IT)");
            }

            backupSaveTimer.Start();
        }


        public override void StartNetworking()
        {
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.SaveRequest, GetSaveResponse);
            NetSubscriber.TrySubscribe(MessageType.SavePublished, ProcessSaveReceived);
        }

        public bool LoadOverride(byte[] uncompressed)
        {
            if (onlineServers.onlineServers.Count != 0)
                return false;


            LatestSave = uncompressed.Compress();
            SandboxSizeChanged?.Invoke((uint)LatestSave.Length);

            return true;
        }



        private void SaveTimer_Elapsed(object sender, ElapsedEventArgs e)
        {
            //Need to check queue

            try
            {
                if (NeedsBackup)
                {
                    UpdateBackups(LatestSave, configs.MainConfigs.MaxSandboxBackups);
                    log.Info($"Saved {LatestSave.Length} bytes to file");
                }
            }
            catch (Exception ex)
            {
                // Handle the exception, e.g., log it or retry
                log.Fatal(ex, $"Failed to write message to file!");
            }
            finally
            {
                //Reset save data
                if (NeedsBackup)
                    NeedsBackup = false;
            }


            //Reset timer check
            backupSaveTimer.Start();
        }

        public void UpdateBackups(byte[] latestSave, int minBackups)
        {
            if (latestSave == null)
                return;

            string searchPattern = "*.bak";
            string[] backupFiles = Directory.GetFiles(SaveFolder, searchPattern);

            // Sort the backup files by their timestamp
            Array.Sort(backupFiles, StringComparer.OrdinalIgnoreCase);

            // Check if the number of backups is already at or above the minimum
            if (backupFiles.Length >= minBackups)
            {
                // Delete the oldest backup files until the number of backups reaches the minimum
                int filesToDelete = backupFiles.Length - minBackups + 1;
                for (int i = 0; i < filesToDelete; i++)
                {
                    File.Delete(backupFiles[i]);
                }
            }

            DateTime currentTimeStamp = DateTime.Now;
            string backupFileName = $"sandbox_{currentTimeStamp:yyyyMMddHHmmss}.bak";
            string backupFilePath = Path.Combine(SaveFolder, backupFileName);

            // Rename the existing file to the backup file
            using (MemoryStream mem = new MemoryStream(latestSave))
            using (DeflateStream dstream = new DeflateStream(mem, CompressionMode.Decompress))
            using (FileStream fs = File.Create(backupFilePath))
            {
                dstream.CopyTo(fs);
            }

            log.Info("Finished creating backup file " + backupFileName);
        }

        //Should only be save request
        private Task<bool> GetSaveResponse(Msg Received)
        {
            if (!Received.GetMessage(out ServerSaveStructure msg) || !msg.RequestingSave)
                return Task.FromResult(false);


            if (LatestSave == null)
            {
                msg.EmptySave = true;
                log.Warn("This is new save!");

            }
            else
            {
                msg.EmptySave = false;
                msg.SaveData = LatestSave;
            }

            Received.UpdateMessageData(msg);
            return Task.FromResult(true);
        }


        private void ProcessSaveReceived(Msg Received)
        {
            if (Received.fromServer <= 1)
                return;


            if (!Received.GetMessage(out ServerSaveStructure msg) || msg.RequestingSave)
                return;

            Save(msg.SaveData);
        }

        public void Save(byte[] data)
        {
            currentSaveCancelToken.Cancel();
            currentSaveCancelToken = new CancellationTokenSource();

            CommandSync.allMsgs.Clear();
            LatestSave = data;
            NeedsBackup = true;

            currentSaveTimer.Change(CurrentSaveTimeout, Timeout.InfiniteTimeSpan);

            SandboxSizeChanged?.Invoke((uint)LatestSave.Length);
        }


        private void OnCurrentSaveTimer(object state)
        {
            byte[] data = LatestSave;
            if (data == null || data.Length == 0)
                return;

            CancellationToken cancelToken = currentSaveCancelToken.Token;

            try
            {
                using (MemoryStream mem = new MemoryStream(data))
                using (DeflateStream dstream = new DeflateStream(mem, CompressionMode.Decompress))
                {
                    if(cancelToken.IsCancellationRequested)
                        return;

                    lock(currentSaveLock)
                    {
                        using (FileStream file = File.Create(FilePath))
                        {
                            StreamUtils.CopyTo(dstream, file, cancelToken);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                log.Error(ex, "Failed to save sandbox.sbc!");
            }

        }




    }
}
