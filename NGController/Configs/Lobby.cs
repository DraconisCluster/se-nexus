using NexusAPI.Structures;

namespace NGController.Configs
{
    [System.Reflection.Obfuscation()]
    public class Lobby : SharedViewModel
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
