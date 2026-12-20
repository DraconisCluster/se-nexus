using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NGController.SQL.Tables
{
    [Table("factions", Schema = "public")]
    [System.Reflection.Obfuscation()]
    public class MemberTable
    {
        [Key]
        public long MemberID { get; set; }

        public bool IsLeader { get; set; }

        public bool IsFounder { get; set; }

        public DateTime DateUpdate { get; set; }

    }
}
