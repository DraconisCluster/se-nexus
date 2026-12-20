using Discord;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace NGController.Discord
{
    public class DiscordResponse : IDisposable
    {
        private IInteractionContext ctx;
        private bool isDefered = false;


        public DiscordResponse(IInteractionContext context)
        {
            ctx = context;
        }


        public async Task DeferAsync()
        {
            isDefered = true;
            await ctx.Interaction.DeferAsync();
        }

        public void Dispose()
        {
        }

        public async Task RespondAsync(string response)
        {
            if(string.IsNullOrEmpty(response))
            {
                return;
            }



            if (isDefered)
            {
                await ctx.Interaction.ModifyOriginalResponseAsync((msg) =>
                {
                    msg.Content = response;
                });
            }
            else
            {
                await ctx.Interaction.RespondAsync(response);
            }
        }

        public async Task RespondAsync(Embed response)
        {
            if (isDefered)
            {
                await ctx.Interaction.ModifyOriginalResponseAsync((msg) =>
                {
                    msg.Embed = response;
                });
            }
            else
            {
                await ctx.Interaction.RespondAsync(embed: response);
            }
        }

        public async Task RespondWithFile(string filecontent, string filename, string msg = "")
        {
            // Convert the string to a byte array
            byte[] fileBytes = Encoding.UTF8.GetBytes(filecontent);

            // Create a memory stream from the byte array
            using (MemoryStream memoryStream = new MemoryStream(fileBytes))
            {
                // Send the file in response
                await ctx.Channel.SendFileAsync(memoryStream, filename, msg);
            }

         
            
        }


    }
}
