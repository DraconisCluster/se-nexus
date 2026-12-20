using NexusAPI.Attributes;
using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using ProtoBuf;
using System.Xml.Serialization;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class ModItem : ConfigModelBase
    {
        private ModItemData _data = new ModItemData();

        public ModItem()
        {

        }

        public ModItemData Serializable => _data;


        public ulong modID
        {
            get => _data.modID; 
            set => SetValue(x => _data.modID = x, value);
        }

        public string modName
        {
            get => _data.modName; 
            set => SetValue(x => _data.modName = x, value);
        }

        public string modURL
        {
            get => _data.modURL; 
            set => SetValue(x => _data.modURL = x, value);
        }
    }
}
