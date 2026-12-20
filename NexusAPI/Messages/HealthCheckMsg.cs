using NexusAPI.Networking;
using ProtoBuf;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class HealthCheckMsg : MessageBase
    {

        [ProtoMember(1)]
        public List<IdentityHealth> identityHealths;

        [ProtoMember(2)]
        public List<FactionHealth> factionsHealth;

        [ProtoMember(3)]
        public List<EconHealth> economyHealth;

        [ProtoMember(20)]
        public byte fromServerID;


        public HealthCheckMsg() { }

        public HealthCheckMsg(List<IdentityHealth> identities, List<FactionHealth> factions)
        {
            this.identityHealths = identities;
            this.factionsHealth = factions;
        }


        public void SortData()
        {
            identityHealths.Sort((p1, p2) => p1.Identity.CompareTo(p2.Identity));
            factionsHealth.Sort((p1, p2) => p1.FactionID.CompareTo(p2.FactionID));
        }




        [ProtoContract]
        public class IdentityHealth
        {
            [ProtoMember(1)]
            public long Identity;
            [ProtoMember(2)]
            public ulong SteamID;
            [ProtoMember(3)]
            public string Name;
            [ProtoMember(4)]
            public bool IsNPC;

            public override bool Equals(object obj)
            {
                if (obj is IdentityHealth other)
                {
                    return Identity == other.Identity && Name == other.Name && SteamID == other.SteamID && IsNPC == other.IsNPC;
                }
                return false;
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(Identity, Name, SteamID, IsNPC);
            }

            public override string ToString()
            {
                return $"{Name} SteamID: {SteamID} Identity: {Identity} IsNPC: {IsNPC}";
            }



        }

        [ProtoContract]
        public class FactionHealth
        {
            [ProtoMember(1)]
            public long FactionID;
            [ProtoMember(2)]
            public long FounderId;
            [ProtoMember(3)]
            public string Tag;

            [ProtoMember(4)]
            public List<long> members;

            [ProtoMember(5)]
            public bool AutoAcceptMembers;

            [ProtoMember(6)]
            public bool AutoAcceptPeace;

            public override bool Equals(object obj)
            {
                if (obj is FactionHealth other)
                {
                    return FactionID == other.FactionID && 
                        FounderId == other.FounderId && 
                        Tag == other.Tag && 
                        members.SequenceEqual(other.members) && 
                        AutoAcceptMembers == other.AutoAcceptMembers && 
                        AutoAcceptPeace == other.AutoAcceptPeace;
                }
                return false;
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(FactionID, FounderId, Tag, members.Count, AutoAcceptMembers, AutoAcceptPeace);
            }

            public override string ToString()
            {
                return $"{Tag} FactionID: {FactionID} Founder: {FounderId} Members: {members.Count}";
            }
        }


        [ProtoContract]
        public class EconHealth
        {
            [ProtoMember(1)]
            public long AccountID;
            [ProtoMember(2)]
            public long Balance;

            public override bool Equals(object obj)
            {
                if (obj is EconHealth other)
                {
                    return AccountID == other.AccountID &&
                        Balance == other.Balance;
                }
                return false;
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(AccountID, Balance);
            }

            public override string ToString()
            {
                return $"Account {AccountID} Balance: {Balance}";
            }
        }





     }
}
