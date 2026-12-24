using System;
using PluginSdk.Commands;
using VRage.Game.ModAPI;

// The chat commands as Magnetar sees them. Each one forwards to the shared command class in NGPlugin/Commands, which
// holds the actual behavior. A command added there needs an entry here, with the same description and permission.
namespace NGPlugin.Commands.Magnetar
{
    internal static class CommandRoots
    {
        public static readonly Type[] All =
        {
            typeof(NexusRoot),
            typeof(DiscordRoot),
            typeof(LobbyRoot),
            typeof(WarpRoot),
            typeof(WarpListRoot)
        };

        public static T With<T>(CommandContext context) where T : Torch.Commands.CommandModule, new() =>
            new T { Context = new Torch.Commands.CommandContext(context) };
    }

    [CommandRoot("nexus", "Nexus", "Nexus server and sector commands")]
    public class NexusRoot : CommandModule
    {
        private IngameCommands Shared => CommandRoots.With<IngameCommands>(Context);

        [Command("sectors", "Lists all sectors in the current world")]
        [Permission(MyPromoteLevel.None)]
        public void GetSectors(bool AddGps = false) => Shared.GetSectors(AddGps);

        [Command("getsectors", "obsolete command: use !nexus sectors")]
        [Permission(MyPromoteLevel.None)]
        public void CommandRedirect() => Shared.CommandRedirect();

        [Command("lobby", "Sends you back to the lobby server")]
        [Permission(MyPromoteLevel.None)]
        public void GoToLobby() => Shared.GoToLobby();

        [Command("nearestsector", "Gets the Nearest Sector")]
        [Permission(MyPromoteLevel.None)]
        public void GetNearestSector() => Shared.GetNearestSector();

        [Command("switch", "Admin switch to a sector: !nexus switch <clusterID> <sector ID or \"name\">. Leave out the sector to list them")]
        [Permission(MyPromoteLevel.Admin)]
        public void Switch(byte clusterID, string sector = "") => Shared.Switch(clusterID, sector);

        [Command("onlineservers", "Admin Switch Servers")]
        [Permission(MyPromoteLevel.None)]
        public void GetOnlineServer() => Shared.GetOnlineServer();

        [Command("refreshcharacter", "Refreshes Character and syncs control with server")]
        [Permission(MyPromoteLevel.None)]
        public void RefreshCharacter() => Shared.RefreshCharacter();

        [Command("info", "Gets Server/Sector Info")]
        [Permission(MyPromoteLevel.Admin)]
        public void Info() => Shared.Info();
    }

    [CommandRoot("d", "NexusLink", "Links your account and faction to Discord")]
    public class DiscordRoot : CommandModule
    {
        private DiscordLinkCommands Shared => CommandRoots.With<DiscordLinkCommands>(Context);

        [Command("link", "Links your ingame steamID to the backend database. (Run discord command first)")]
        [Permission(MyPromoteLevel.None)]
        public void dLink(int key) => Shared.dLink(key);

        [Command("factionlink", "Links your faction's chat to discord")]
        [Permission(MyPromoteLevel.None)]
        public void dFaction() => Shared.dFaction();
    }

    [CommandRoot("lobby", "Nexus", "Sends you back to the lobby server")]
    public class LobbyRoot : CommandModule
    {
        [Command("", "Sends you back to the lobby server")]
        [Permission(MyPromoteLevel.None)]
        public void GoToLobby() => CommandRoots.With<LobbyCommands>(Context).GoToLobby();
    }

    [CommandRoot("warp", "Nexus", "Teleport to a warp point")]
    public class WarpRoot : CommandModule
    {
        [Command("", "Teleport to a warp point")]
        [Permission(MyPromoteLevel.None)]
        public void ExecuteWarp(string warpName) => CommandRoots.With<WarpCommands>(Context).ExecuteWarp(warpName);
    }

    [CommandRoot("warplist", "Nexus", "List all available warps")]
    public class WarpListRoot : CommandModule
    {
        [Command("", "List all available warps")]
        [Permission(MyPromoteLevel.None)]
        public void ListWarps() => CommandRoots.With<WarpCommands>(Context).ListWarps();
    }
}
