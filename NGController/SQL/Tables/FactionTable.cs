using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NGController.SQL.Tables
{
    [Table("factions", Schema = "public")]

    [System.Reflection.Obfuscation()]
    public class FactionTable
    {
        [Key]
        [Column("factionid")]
        public long FactionID { get; set; }

        [Column("tag")]
        public string Tag { get; set; }

        [Column("name")]
        public string Name { get; set; }

        [Column("description")]
        public string Description { get; set; }

        [Column("privateinfo")]
        public string PrivateInfo { get; set; }

        [Column("autoacceptmember")]
        public bool AutoAcceptMember { get; set; }

        [Column("autoacceptpeace")]
        public bool AutoAcceptPeace { get; set; }

        [Column("accepthumans")]
        public bool AcceptHumans { get; set; }

        [Column("enablefriendlyfire")]
        public bool EnableFriendlyFire { get; set; }

        [Column("factiontype")]
        public int FactionType { get; set; }

        [Column("stations")]
        //May not be needed
        public object Stations { get; set; }

        [Column("customcolor")]
        public byte[] CustomColor { get; set; }

        [Column("iconcolor")]
        public byte[] IconColor { get; set; }

        [Column("factionicon")]
        public string FactionIcon { get; set; }

        [Column("transferedpcudelta")]
        public int TransferedPCUDelta { get; set; }

        [Column("score")]
        public int Score { get; set; }

        [Column("objectivepercantage")]
        public float ObjectivePercantage { get; set; }

        [Column("factioniconWorkShopid")]
        public ulong FactionIconWorkShopID { get; set; }

        [Column("factioniconworkshopservicename")]
        public string FactionIconWorkShopServiceName { get; set; }




        /* Econ */
        [Column("balance")]
        public long Balance { get; set; }

        [Column("balancechangehistory")]
        public object BalanceChangeHistory { get; set; }
    }
}
