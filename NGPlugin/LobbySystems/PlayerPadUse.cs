using ProtoBuf;
using System;

namespace NGPlugin.LobbySystems
{
    [ProtoContract]
    public class PlayerPadUse
    {
        [ProtoMember(1)]
        public DateTime LastUse;

        [ProtoMember(2)]
        public int Count;

        [ProtoMember(3)]
        public ulong SteamID;

        public PlayerPadUse() { }

        public PlayerPadUse(ulong steamID)
        {
            LastUse = DateTime.Now;
            Count = 1;
            SteamID = steamID;
        }
    }
}
