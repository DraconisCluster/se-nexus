using System;
using System.IO;
using System.Threading;
using System.Xml.Serialization;
using Microsoft.Extensions.Logging;

namespace NGController.Web.Configs
{
    /// Loads and saves one XML config file. Same on-disk format as NexusAPI's SharedPersistent, so WPF .cfg files load unchanged.
    /// Changes are explicit: callers Clone() the data, edit the copy, then Replace() it. No autosave.
    public sealed class ConfigStore<T> where T : new()
    {
        private readonly ILogger logger;
        private readonly Action<T> onLoaded;
        private readonly object sync = new object();
        private readonly XmlSerializer serializer = new XmlSerializer(typeof(T));

        public string Path { get; }

        /// Current live data. Replaced only through Replace().
        public T Data { get; private set; }

        private ConfigStore(string path, ILogger logger, Action<T> onLoaded)
        {
            Path = path;
            this.logger = logger;
            this.onLoaded = onLoaded;
        }

        /// Loads the file, or writes defaults if it does not exist. onLoaded runs on every instance that enters the live tree (for wiring parent links).
        /// A file that cannot be parsed is renamed to *.corrupt-{time} first, so nothing is silently overwritten.
        public static ConfigStore<T> Load(string path, ILogger logger, Action<T> onLoaded = null)
        {
            var store = new ConfigStore<T>(path, logger, onLoaded);
            store.Data = store.ReadOrDefault();
            onLoaded?.Invoke(store.Data);

            if (!File.Exists(path))
                store.WriteFile(store.Data);

            return store;
        }

        /// Deep copy via the same XML round-trip used on disk. Edit the copy, never the live data.
        public T Clone()
        {
            lock (sync)
            {
                using (var buffer = new MemoryStream())
                {
                    serializer.Serialize(buffer, Data);
                    buffer.Position = 0;
                    var copy = (T)serializer.Deserialize(buffer);
                    onLoaded?.Invoke(copy);
                    return copy;
                }
            }
        }

        /// Writes the new data to disk first, then makes it live. If the write fails, the live data is unchanged.
        /// Throws IOException on write failure.
        public void Replace(T newData)
        {
            lock (sync)
            {
                onLoaded?.Invoke(newData);
                WriteFile(newData);
                Data = newData;
            }
        }

        private T ReadOrDefault()
        {
            if (!File.Exists(Path))
                return new T();

            try
            {
                using (var reader = File.OpenText(Path))
                    return (T)serializer.Deserialize(reader);
            }
            catch (Exception ex)
            {
                string backup = $"{Path}.corrupt-{DateTime.UtcNow:yyyyMMddHHmmss}";
                logger.LogError(ex, "Config {Path} could not be read. Moved to {Backup} and using defaults.", Path, backup);
                File.Move(Path, backup);
                return new T();
            }
        }

        /// Temp file then replace, so a crash mid-write cannot leave a truncated config.
        private void WriteFile(T data)
        {
            string tmp = Path + ".tmp";
            using (var file = File.Create(tmp))
                serializer.Serialize(file, data);

            File.Move(tmp, Path, overwrite: true);
        }
    }
}
