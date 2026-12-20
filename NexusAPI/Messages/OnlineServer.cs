using NexusAPI.ConfigAPI;
using NexusAPI.Networking;
using NexusAPI.Structures;
using ProtoBuf;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class OnlineServer : MessageBase, IEquatable<OnlineServer>
    {
        [ProtoMember(2, IsRequired = true)]
        public List<OnlinePlayer> Players = new List<OnlinePlayer>();

        [ProtoMember(5)]
        public byte ServerId { get; set; }

        [ProtoMember(6)]
        public ulong LobbyID { get; set; }

        [ProtoMember(10, IsRequired = true)]
        public DateTime sentTime { get; set; } = DateTime.UtcNow;

        [ProtoMember(15)]
        public DateTime ReceivedTime { get; set; }


        [ProtoMember(20)]
        public ServerStatus status { get; set; }

        [ProtoMember(25)]
        public TimeSpan upTime { get; set; }

        [ProtoMember(30)]
        public ushort onlinePlayersCount { get; set; }

        [ProtoMember(32), DefaultValue((ushort)0)]
        public ushort maxPlayers { get; set; } = 0;

        [ProtoMember(35)]
        public string gameVersion { get; set; }

        [ProtoMember(40)]
        public string torchVersion { get; set; }

        [ProtoMember(45)]
        public float simSpeed { get; set; }

        [ProtoMember(50)]
        public int totalGrids { get; set; }

        [ProtoMember(55)]
        public string displayName { get; set; }

        [ProtoMember(60)]
        public ServerType serverSyncType { get; set; }


        [ProtoMember(150, IsRequired = true)]
        public List<ulong> onlinePlayers { get; set; } = new List<ulong>();

        public bool Equals(OnlineServer other)
        {
            return other.ServerId == this.ServerId;
        }
    }
}
