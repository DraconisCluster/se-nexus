using System;
using System.Text;
using NexusAPI.Messages;
using NGPlugin.Utilities;
using PluginSdk.Commands;
using Sandbox.Game.Multiplayer;
using VRage.Game;
using VRage.Game.ModAPI;

namespace NGPlugin.SyncComponents.Chat
{
    /// <summary>
    /// Runs controller commands through Magnetar's chat commands: those of Nexus, of other plugins, and Magnetar's own.
    /// </summary>
    public partial class CommandSync
    {
        private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(60);

        private void RunTorchCommandTask(TorchCommandMsg msg)
        {
            var responder = new ControllerResponder(msg);
            var console = new CommandCaller(Sync.MyId, 0, "Nexus Controller", MyPromoteLevel.Owner, isConsole: true);
            bool found = false;

            try
            {
                if (!GameThread.RunBlocking(() => found = ServerCommands.Execute("!" + msg.TorchCommand, console, responder), CommandTimeout))
                    msg.ErrorMessage = $"Command '{msg.TorchCommand}' Timed out! Command was taking longer than 60 sec to complete!";
                else if (!found)
                    msg.ErrorMessage = $"Command {msg.TorchCommand} not found!";
            }
            catch (Exception ex)
            {
                msg.ErrorMessage = ex.ToString();
            }

            responder.Finish(found && msg.ErrorMessage == null);
        }

        /// <summary>
        /// Collects the replies of a command and sends them to the controller when it returns. Replies after that,
        /// from commands that wait for something, are sent one by one.
        /// </summary>
        private sealed class ControllerResponder : ICommandResponder
        {
            private readonly TorchCommandMsg msg;
            private readonly StringBuilder response = new StringBuilder();
            private bool failed;
            private bool finished;

            public ControllerResponder(TorchCommandMsg msg)
            {
                this.msg = msg;
            }

            public void Send(in CommandReply reply, in CommandCaller caller)
            {
                lock (response)
                {
                    if (finished)
                    {
                        msg.UpdateMessage(reply.Text);
                        msg.PublishToController();
                        return;
                    }

                    // Magnetar reports bad arguments and exceptions as a red reply
                    failed |= reply.Font == MyFontEnum.Red;
                    response.AppendLine(reply.Text);
                }
            }

            public void Finish(bool completed)
            {
                lock (response)
                {
                    finished = true;
                    msg.Successful = completed && !failed;
                    if (completed)
                        msg.Response = response.ToString();

                    if (msg.Successful)
                        Log.Info("Command {0} finished!", msg.TorchCommand);
                    else
                        Log.Error("Error executing command: {0} {1}", msg.TorchCommand, msg.ErrorMessage ?? msg.Response);

                    msg.PublishToController();
                }
            }
        }
    }
}
