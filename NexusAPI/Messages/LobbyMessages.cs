using NexusAPI.Networking;
using ProtoBuf;
using System.Collections.Generic;
using System.ComponentModel;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class LobbySyncMessage : MessageBase
    {
        [ProtoMember(2)]
        public readonly List<PlayerData> Data;
        public LobbySyncMessage(List<PlayerData> AllPlayers)
        {
            Data = AllPlayers;
        }

        public LobbySyncMessage() { }
    }



    [ProtoContract]
    public class PlayerData : MessageBase
    {
        [ProtoMember(2)]
        public readonly ulong SteamID;
        [ProtoMember(3)]
        public readonly string PlayerName;
        [ProtoMember(7), DefaultValue("")]
        public string LastServerName = "";
        [ProtoMember(8)]
        public byte LastServerID;

        public PlayerData(ulong PlayerID, string Name)
        {
            SteamID = PlayerID;
            PlayerName = Name;
        }

        public PlayerData() { }
    }
}
