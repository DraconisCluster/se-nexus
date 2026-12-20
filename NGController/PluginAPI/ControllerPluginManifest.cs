using System;

namespace NGController.PluginAPI
{
    [Serializable]
    public class ControllerPluginManifest
    {
        public string PluginName { get; set; }

        public Version PluginVersion { get; set; }

        public Version MinControllerVersion { get; set; }

        public Version MaxControllerVersion { get; set; }

        public Guid PluginGUID { get; set; }

        public bool IsBeta { get; set; }

        public string Author { get; set; }

        public string Description { get; set; }

        public string AuthorURL { get; set; }

        public string PluginURL { get; set; }

    }
}
