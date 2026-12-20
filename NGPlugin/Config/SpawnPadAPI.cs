using NGPlugin.LobbySystems;
using ProtoBuf;
using System.Collections.Generic;
using VRage.Game.ModAPI;

namespace NGPlugin.Config
{
    [ProtoContract]
    public class SpawnPadAPI
    {
        [ProtoMember(5)]
        public int MinPlayers { get; set; }

        [ProtoMember(10)]
        public int MaxPlayers { get; set; }

        [ProtoMember(15)]
        public int MaxSpawnsForPlayer { get; set; }

        [ProtoMember(20)]
        public double SpawnTimer { get; set; }

        [ProtoMember(25)]
        public string CustomSpawnData { get; set; }

        [ProtoMember(30)]
        public MyPromoteLevel MinimumRole { get; set; }

        [ProtoMember(35)]
        public int TotalSpawnsCount { get; set; }

        public List<PlayerPadUse> PadUses { get; set; }




        public SpawnPadAPI() { }

        public SpawnPadAPI(SpawnPad pad)
        {
            this.MinPlayers = pad.MinPlayers;
            this.MaxPlayers = pad.MaxPlayers;
            this.MaxSpawnsForPlayer = pad.MaxSpawnsForPlayer;
            this.SpawnTimer = pad.SpawnTimer;
            this.CustomSpawnData = pad.CustomSpawnData;
            this.MinimumRole = pad.MinimumRole;
            this.TotalSpawnsCount = pad.TotalSpawnsCount;
        }

    }
}
