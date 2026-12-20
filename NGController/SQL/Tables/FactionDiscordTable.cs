using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NGController.SQL.Tables
{
    [Table("factiondiscords", Schema = "public")]
    [System.Reflection.Obfuscation()]
    public class FactionDiscordTable
    {

        [Key]
        public long FactionID { get; set; }

        public string Tag { get; set; }
        public string Name { get; set; }
        public ulong FounderID { get; set; }
        public ulong FounderDiscordID { get; set; }
        public ulong DiscordGuildID { get; set; }
        public ulong DiscordChannelID { get; set; }
    }
}
