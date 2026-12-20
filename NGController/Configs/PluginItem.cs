using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using System;

namespace NGController.Configs
{
    [System.Reflection.Obfuscation()]
    public class PluginItem : SharedViewModel
    {
        private PluginItemData _data = new PluginItemData();
        public PluginItem()
        {

        }

        public PluginItemData Serializable => _data;

        public Guid PluginGUID
        {
            get => _data.PluginGUID; 
            set => SetValue(x => _data.PluginGUID = x, value);
        }


        public string PluginName
        {
            get => _data.PluginName; 
            set => SetValue(x => _data.PluginName = x, value);
        }
    }
}
