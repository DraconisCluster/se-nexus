using NexusAPI.Attributes;
using NexusAPI.Structures;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NGController.Web.Configs
{
    [System.Reflection.Obfuscation()]
    public class Lobby : ConfigModelBase
    {
        private LobbyData _data = new LobbyData();

        public Lobby() { }

        public LobbyData Serializable => _data;

        public byte ServerID
        {
            get => _data.ServerID;
            set => SetValue(x => _data.ServerID = x, value);
        }
    }
}
