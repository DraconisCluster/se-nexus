using System;
using System.Collections.Generic;
using NGPlugin.Utilities;
using PluginSdk.Commands;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

// Lets the shared command classes in NGPlugin/Commands compile and run here. The attributes are only read by Torch:
// the commands Magnetar sees are declared in Commands/CommandRoots.cs, which forward to these classes.
namespace Torch.Commands
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CategoryAttribute : Attribute
    {
        public string Category { get; }

        public CategoryAttribute(string category)
        {
            Category = category;
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class CommandAttribute : Attribute
    {
        public string Name { get; }
        public string Description { get; }

        public CommandAttribute(string name, string description = "")
        {
            Name = name;
            Description = description;
        }
    }

    public abstract class CommandModule
    {
        public CommandContext Context { get; internal set; }
    }

    public sealed class CommandContext
    {
        private readonly PluginSdk.Commands.CommandContext context;

        internal CommandContext(PluginSdk.Commands.CommandContext context)
        {
            this.context = context;
        }

        /// <summary>The player who ran the command, or null if the server or the controller sent it.</summary>
        public IMyPlayer Player
        {
            get
            {
                // The controller can send commands before the world is loaded
                if (MySession.Static == null)
                    return null;

                return MySession.Static.Players.TryGetPlayerBySteamId(context.Caller.SteamId, out MyPlayer player) ? player : null;
            }
        }

        public IReadOnlyList<string> Args => context.Args;

        public string RawArgs => context.RawArgs;

        public void Respond(string message, string sender = null, string font = null) =>
            Respond(message, default, sender, font);

        public void Respond(string message, Color color, string sender = null, string font = null)
        {
            var reply = new CommandReply(message, color == default ? (Color?)null : color, font ?? MyFontEnum.White, sender);

            // Commands that wait for the controller answer from another thread
            GameThread.Run(() => context.Respond(reply));
        }
    }
}

namespace Torch.Commands.Permissions
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class PermissionAttribute : Attribute
    {
        public MyPromoteLevel PromoteLevel { get; }

        public PermissionAttribute(MyPromoteLevel promoteLevel)
        {
            PromoteLevel = promoteLevel;
        }
    }
}
