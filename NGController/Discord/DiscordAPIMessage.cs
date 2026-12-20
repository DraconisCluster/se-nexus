using Discord;
using NexusAPI.Messages;
using ProtoBuf;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Color = Discord.Color;
using System.ComponentModel;
using System.Linq;
using NGController.Configs;
using NGController.Services;

namespace NGController.Discord
{
    [ProtoContract]
    public class DiscordAPIMessage
    {

        public enum discordMessageType : byte
        {
            GlobalChat,
            AdminChat,
            FactionChat
        }

        //Is embeded
        [ProtoMember(1)]
        public bool IsEmbed;

        [ProtoMember(10)]
        public ulong ChannelID;

        //Weather this should be sent to discord or log
        [ProtoMember(20)]
        public bool IsDiscordResponse;

        [ProtoMember(30)]
        public ulong DiscordAuthor;



        //Embed Title
        [ProtoMember(41)]
        public string EmbedTitle;

        //Message/Embed description
        [ProtoMember(42), DefaultValue("")]
        public string Message = "";

        //EmbedFotter
        [ProtoMember(43)]
        public string EmbedFooter;
        //Embed Color
        [ProtoMember(44), DefaultValue(3453419u)]
        public uint EmbedHexColor = 3453419u;


        public byte fromServer = 0;

        public DiscordAPIMessage() { }


        public DiscordAPIMessage(ulong channelID, string message, bool IsEmbed = false, string EmbedTitle = "", string EmbedFooter = "")
        {
            this.ChannelID = channelID;
            this.Message = message;
            this.IsEmbed = IsEmbed;
            this.EmbedTitle = EmbedTitle;
            this.EmbedFooter = EmbedFooter;

        }

        public DiscordAPIMessage(TorchCommandMsg msg, byte fromServer)
        {
            this.IsEmbed = true;
            this.EmbedTitle = "";
            this.Message = msg.Response;
            this.EmbedFooter = "";
            this.ChannelID = msg.Channel;
            this.fromServer = fromServer;
        }




        public async Task TrySendMessage(ITextChannel channel, bool isLast = false)
        {
            if (string.IsNullOrEmpty(Message))
                return; //Not do anything



            if (IsEmbed)
            {
                if (Message.Length > 4000)
                {
                    using (var memoryStream = new MemoryStream(Encoding.UTF8.GetBytes(Message)))
                    {
                        // Create a FileAttachment to send the MemoryStream as an attachment

                        // Send the file as an attachment
                        await channel.SendFileAsync(memoryStream, $"large_message{fromServer}.txt", $"Command reply from server **{fromServer}** was too large. Here is the message as a file:");
                        return;
                    }
                }

                if (string.IsNullOrEmpty(EmbedTitle))
                {
                    Server server = ControllerConfigService.Current.ConfiguredServers.FirstOrDefault(x => x.ServerID == fromServer);
                    EmbedTitle = $"[{fromServer}] - {server.Name}" ?? $"Server [{fromServer}]";
                }

                Color discordColor = new Color(EmbedHexColor);
                EmbedBuilder embed = new EmbedBuilder
                {
                    Title = EmbedTitle,
                    Footer = new EmbedFooterBuilder { Text = EmbedFooter },
                    Color = discordColor,
                    Description = Message

                };


                await channel.SendMessageAsync(embed: embed.Build());
                return;
            }
            else
            {
                int i = 0;
                const int msgSizeLimit = 1900;

                while (i < Message.Length)
                {
                    int remainingLength = Message.Length - i;
                    if (remainingLength <= msgSizeLimit)
                    {
                        await channel.SendMessageAsync(Message.Substring(i));
                        return;
                    }

                    int newLineChar = Message.LastIndexOfAny(new char[]{' ','\n'}, i + msgSizeLimit, msgSizeLimit);
                    if (newLineChar >= 0)
                    {
                        int segmentLength = (newLineChar - i) + 1;
                        await channel.SendMessageAsync(Message.Substring(i, segmentLength));
                        i += segmentLength;
                        continue;
                    }

                    i += msgSizeLimit;
                    await channel.SendMessageAsync(Message.Substring(i, msgSizeLimit));
                }
            }
        }
    }
}
