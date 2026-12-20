using ProtoBuf;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using static NexusAPI.Messages.PlayerMetadataMessage;

namespace NGController.SQL.Tables
{
    [Table("playeridentities", Schema = "public")]
    [System.Reflection.Obfuscation()]
    public class IdentityTable 
    {
        [Key]
        public ulong SteamID { get; set; }

        public long IdentityId { get; set; }

        public ulong DiscordID { get; set; }

        public string DisplayName { get; set; }

        /* Times */
        public DateTime LastLoginTime { get; set; }

        public DateTime LastLogoutTime { get; set; }

        public DateTime DateJoined { get; set; }

        public TimeSpan PlayTime { get; set; }

        /// <summary>
        /// Laser server is the previous server that they are logged out on/ It only gets officially updated when transfers happen
        /// </summary>
        public byte LastServer { get; set; }

        public byte PreviousServer { get; set; }

        /// <summary>
        /// Current server the player is on. Could be waiting in lobby
        /// </summary>

        public byte OnServer { get; set; }
        public long TotalTransfers { get; set; }
        public byte[] PlayerData { get; set; }

        [Column(TypeName = "jsonb")]
        public string CustomData { get; set; }

        public int AdminSettings { get; set; }

        public bool CreativeToolsEnabled { get; set; }
    }

    [ProtoContract]
    public class SQLPlayerData
    {


        [ProtoMember(10, IsRequired = true)]
        public List<PlayerBinaryData> Server = new List<PlayerBinaryData>();


        public bool TryGetData(byte clusterID, out PlayerBinaryData data)
        {
            data = Server.FirstOrDefault(x => x.OnCluster == clusterID);
            return data != null;    
        }

        public void SetData(PlayerBinaryData data)
        {
            bool updated = false;
            for(int i = Server.Count - 1; i >= 0; i--)
            {
                if (Server[i].OnCluster == data.OnCluster)
                {
                    updated = true;
                    Server[i] = data;
                }
            }

            if (!updated)
            {
                Server.Add(data);
            }



        }



        public SQLPlayerData() { }
    }

   
}
