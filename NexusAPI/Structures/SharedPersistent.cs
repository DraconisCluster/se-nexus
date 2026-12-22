using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Xml.Serialization;

namespace NexusAPI.Structures
{
    [Serializable]
    public sealed class SharedPersistent<T> : IDisposable where T : new()
    {

        public string Path { get; set; }
        private T _data;
        public T Data
        {
            get => _data;
            private set
            {
                if (_data is INotifyPropertyChanged npc1)
                    npc1.PropertyChanged -= OnPropertyChanged;
                _data = value;
                if (_data is INotifyPropertyChanged npc2)
                    npc2.PropertyChanged += OnPropertyChanged;
            }
        }

        ~SharedPersistent()
        {
            Dispose();
        }

        public SharedPersistent(string path, T data = default)
        {
            if (data is SharedViewModel viewModel)
            {
                //Assign static base isntance
            }


            Path = path;
            Data = data;
        }

        private System.Threading.Timer _saveConfigTimer;

        private void SaveAsync()
        {
            
            if (_saveConfigTimer == null)
            {
                _saveConfigTimer = new Timer((x) => Save());
            }

            _saveConfigTimer.Change(500, -1);
        }

        private void OnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
                SaveAsync();
        }

        public void Save(string path = null)
        {
            if (path == null)
                path = Path;

            try
            {
                
                XmlSerializer ser = new XmlSerializer(typeof(T));
                using (MemoryStream buffer = new MemoryStream())
                {
                    using (TextWriter bufferWriter = new StreamWriter(buffer))
                    {
                        ser.Serialize(buffer, Data);
                        buffer.Position = 0;
                        using (FileStream file = File.Create(path))
                        {
                            buffer.CopyTo(file);
                        }
                    }
                }

            }
#if NEXUS_HEADLESS
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                NLog.LogManager.GetLogger("SharedPersistent").Error(e, $"Failed to save config file {path}");
            }
#else
            catch (IOException e)
            {
                System.Windows.Forms.MessageBox.Show($"Failed to save config file! \n {e.ToString()}", "Nexus Controller Already Running");
                
            }
#endif
        }

        public static SharedPersistent<T> Load(string path, bool saveIfNew = true)
        {
            SharedPersistent<T> config = null;

            if (File.Exists(path))
            {
                try
                {
                    var ser = new XmlSerializer(typeof(T));
                    using (var f = File.OpenText(path))
                    {
                        config = new SharedPersistent<T>(path, (T)ser.Deserialize(f));
                    }
                }
                catch (Exception e)
                {
                    NLog.LogManager.GetLogger("SharedPersistent").Error(e, $"Could not read {path}. Using default values instead.");
                    config = null;
                }
            }
            if (config == null)
                config = new SharedPersistent<T>(path, new T());
            if (!File.Exists(path) && saveIfNew)
                config.Save();




            return config;
        }

        public void Dispose()
        {
            try
            {
                if (Data is INotifyPropertyChanged npc)
                    npc.PropertyChanged -= OnPropertyChanged;
                _saveConfigTimer?.Dispose();
                Save();
            }
            catch
            {
                // ignored
            }
        }
    }


}
