using NexusAPI.Networking;
using ProtoBuf;
using System.Collections.Generic;
using System.Linq;

namespace NexusAPI.Messages
{

    [ProtoContract]
    public class PlayerSectorMessage : MessageBase
    {
        [ProtoMember(5, IsRequired = true)]
        public List<PlayerDef> AllPlayers = new List<PlayerDef>();

        [ProtoMember(6)]
        public bool ReturnToLastSector;

        [ProtoMember(7)]
        public bool ReturnToPreviousSector;


        public PlayerSectorMessage() { }

        public PlayerSectorMessage(List<PlayerDef> Players, bool Return = false)
        {
            AllPlayers = Players.ToList();
            ReturnToLastSector = Return;
        }

        
    }
}
