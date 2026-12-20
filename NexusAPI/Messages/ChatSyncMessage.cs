using NexusAPI.Networking;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class ChatSyncMessage : MessageBase
    {

        public ChatSyncMessage() { }


        [ProtoMember(5)]
        public ulong senderID { get; set; }

        [ProtoMember(10)]
        public long senderIdentity { get; set; }


        [ProtoMember(15)]
        public string Text { get; set; }

        [ProtoMember(20)]
        public ulong Author { get; set; }

        [ProtoMember(22)]
        public string AuthorDisplayName { get; set; }


        [ProtoMember(25)]
        public byte Channel { get; set; }
        
        [ProtoMember(30)]
        public long TargetId { get; set; }

        [ProtoMember(35)]
        public string CustomAuthorName { get; set; }


        [ProtoMember(40)]
        public string FactionDisplayName { get; set; }

        [ProtoMember(41)]
        public uint Color { get; set; }


        [ProtoMember(50)]
        public ulong TargetDiscordChannel { get; set; }

        [ProtoMember(55)]
        public bool IsEmbed { get; set; } = false;

        [ProtoMember(60)]
        public string EmbedTitle { get; set; }

        [ProtoMember(65)]
        public string EmbedFooter { get; set; }






    }
}
