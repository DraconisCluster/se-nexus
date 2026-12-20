using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class PlayerDef
    {
        [ProtoMember(1)]
        public string PlayerName;

        [ProtoMember(2)]
        public ulong SteamID;

        [ProtoMember(3)]
        public long IdentityID;




        [ProtoMember(4)]
        public byte TargetServerID { get; set; }

        [ProtoMember(5)]
        public byte LastServerID { get; set; }

        [ProtoMember(6)]
        public byte PreviousServerID { get; set; }


        private PlayerDef(string name, ulong ID, long Identity, byte TargetServerID)
        {
            PlayerName = name;
            SteamID = ID;
            IdentityID = Identity;
            this.TargetServerID = TargetServerID;
        }

        private PlayerDef(string name, ulong ID, long Identity)
        {
            PlayerName = name;
            SteamID = ID;
            IdentityID = Identity;
        }


        public PlayerDef() { }

        public static PlayerDef GetPlayerWithDestination(string name, ulong ID, long Identity, byte TargetServerID)
        {
            return new PlayerDef(name, ID, Identity, TargetServerID);   
        }

        public static PlayerDef GetPlayerDefinition(string name, ulong ID, long Identity)
        {
            return new PlayerDef(name, ID, Identity);
        }
    }
}
