using Discord.Interactions;
using System.Threading.Tasks;

namespace NGController.Discord.Commands
{

    [Group("myconfigs", "Nexus module commands")]
    public class DiscordUserCommands : InteractionModuleBase
    {
        [SlashCommand("responsetype", "Sets your discord response type")]
        public async Task SetResponseType(bool embeded)
        {
            await Context.Interaction.RespondAsync($"Embeded Responses now set to {embeded}");
        }


    }
}
