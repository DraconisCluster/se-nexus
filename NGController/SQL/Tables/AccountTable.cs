using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NGController.SQL.Tables
{
    [Table("bankaccounts", Schema = "public")]

    [System.Reflection.Obfuscation()]
    public class AccountTable
    {
        [Key]
        public long OwnerIdentityID { get; set; }

        public long Balance { get; set; }

        public object ChangeLog { get; set; }


    }
}
