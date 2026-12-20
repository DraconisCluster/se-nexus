using NLog;
using Sandbox.Game.Entities.Character;
using System;
using System.Linq;
using System.Text;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using NGPlugin.SyncComponents.Gameplay;

namespace NGPlugin.Commands
{
    public class WarpCommands : CommandModule
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        [Command("warplist", "List all available warps")]
        [Permission(MyPromoteLevel.None)]
        public void ListWarps()
        {
            try
            {
                if (Context.Player == null || Context.Player.SteamUserId == 0)
                {
                    Context.Respond("Player not found");
                    return;
                }

                var warps = WarpSync.GetAllWarps();

                if (warps.Length == 0)
                {
                    Context.Respond("No warps available");
                    return;
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"--- Available Warps ({warps.Length}) ---");
                foreach (var warp in warps.OrderBy(w => w.WarpName))
                {
                    string cooldownInfo = warp.CooldownSeconds > 0 ? $" [CD: {warp.CooldownSeconds}s]" : "";
                    sb.AppendLine($"• {warp.WarpName}{cooldownInfo}");

                    if (!string.IsNullOrEmpty(warp.Description))
                    {
                        sb.Append($" - {warp.Description}");
                    }
                }
                sb.AppendLine("Use: !warp <name> to teleport");
                Context.Respond(sb.ToString());
            }
            catch (Exception ex)
            {
                Log.Error($"Error listing warps: {ex.Message}");
                Context.Respond("Failed to list warps");
            }
        }

        [Command("warp", "Teleport to a warp point")]
        [Permission(MyPromoteLevel.None)]
        public void ExecuteWarp(string warpName)
        {
            try
            {
                if (Context.Player == null || Context.Player.SteamUserId == 0)
                {
                    Context.Respond("Player not found");
                    return;
                }

                if (Context.Player.Character == null)
                {
                    Context.Respond("You must be in a character to warp");
                    return;
                }

                MyCharacter character = (MyCharacter)Context.Player.Character;

                var warp = WarpSync.GetWarp(warpName);
                if (warp == null)
                {
                    Context.Respond($"Warp '{warpName}' not found. Use: !warp list");
                    return;
                }

                // Check if player can warp
                if (!WarpSync.CanPlayerWarp(Context.Player.SteamUserId, warp, out string reason))
                {
                    Context.Respond($"Cannot warp: {reason}");
                    return;
                }

                // Execute warp
                if (WarpSync.ExecuteWarp(character, warp, out string error))
                {
                    Context.Respond($"Warped to {warp.WarpName}!");
                    Log.Info($"Player {character.DisplayName} ({Context.Player.SteamUserId}) warped to {warp.WarpName}");
                }
                else
                {
                    Context.Respond($"Warp failed: {error}");
                    Log.Warn($"Warp failed for {character.DisplayName}: {error}");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"Error executing warp: {ex.Message}");
                Context.Respond("An error occurred while warping");
            }
        }
    }
}
