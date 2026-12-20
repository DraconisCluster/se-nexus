using NexusAPI.Attributes;
using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using ProtoBuf;
using System;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class PluginItem : ConfigModelBase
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
