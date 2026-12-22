using NexusAPI.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Plugins;
using Torch.Commands;
using Torch.Server;

namespace NGPlugin.SyncComponents.Chat
{
    public partial class CommandSync
    {
        private static CommandManager TorchCommandManager;
        private static Regex argParser = new Regex("(\"[^\"]+\"|\\S+)");

        private readonly TorchServer server;

        public CommandSync(TorchServer server)
        {
            this.server = server;
        }

        public override void Loaded()
        {
            TorchCommandManager = Main.ServerSession.Managers.GetManager<CommandManager>();
            base.Loaded();
        }

        private void RunTorchCommandTask(TorchCommandMsg msg)
        {



            Command tCommand = TorchCommandManager.Commands.GetCommand(msg.TorchCommand, out string args);
            if (tCommand == null)
            {
                msg.ErrorMessage = $"Command {msg.TorchCommand} not found!";

            }
            else
            {
                RunCommand(msg, tCommand, args);
            }


            
            msg.PublishToController();
        }

        private void RunCommand(TorchCommandMsg tCommand, Command GameCommand, string args)
        {
            List<string> splitArgs = argParser.Matches(args).Cast<Match>().Select(x => x.ToString().Replace("\"", "")).ToList();
            NexusCommandHandler handle = new NexusCommandHandler(server, GameCommand.Plugin, Sandbox.Game.Multiplayer.Sync.MyId, args, splitArgs);
            handle.tCommand = tCommand;

            bool invokeSuccess = false;


            try
            {
                server.InvokeBlocking(() => invokeSuccess = GameCommand.TryInvoke(handle), 60000);
            }
            catch (TimeoutException ex)
            {
                tCommand.ErrorMessage = $"Command '{GameCommand.Name}' Timed out! Command was taking longer than 60 sec to complete!";
                return;
            }
            catch (Exception ex)
            {
                tCommand.ErrorMessage = ex.ToString();
                return;
            }



            if (!invokeSuccess)
            {
                string Response = $"{handle.response?.ToString()}! \n An error occured while executing a command: {GameCommand.Name} {handle.RawArgs}. Plugin Source: {GameCommand.Plugin?.Name} v{GameCommand.Plugin?.Version}";
                Log.Error($"Error executing command: {GameCommand.Name}");
                tCommand.Response = Response;
                tCommand.Successful = false;
            }
            else
            {
                tCommand.Successful = true;
                handle.IsFinished = true;
                Log.Info($"Command {GameCommand.Name} finished!");
                tCommand.Response = handle.response.ToString();
            }

        }
    }


    public class NexusCommandHandler : CommandContext
    {
        /// <inheritdoc />
        /// 

        public TorchCommandMsg tCommand;
        public bool IsFinished = false;
        public readonly StringBuilder response = new StringBuilder();


        public NexusCommandHandler(ITorchBase torch, ITorchPlugin plugin, ulong steamIdSender, string rawArgs = null, List<string> args = null) : base(torch, plugin, steamIdSender, rawArgs, args)
        {


        }

        public override void Respond(string message, string sender = null, string font = null)
        {
            response.AppendLine(message);
            
            if (IsFinished)
            {
                tCommand?.UpdateMessage(message);
                tCommand?.PublishToController();
                
            }

            base.Respond(message, sender, font);
        }

    }
}
