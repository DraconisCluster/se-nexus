using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NLog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Media;
using Torch.API;
using Torch.API.Managers;
using Torch.Server;
using Torch.API.Plugins;
using Torch.Commands;

namespace NGPlugin.SyncComponents.Chat
{
    public class CommandSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static DateTime serverStartedLoading;
        private static CommandManager TorchCommandManager;
        private static Regex argParser = new Regex("(\"[^\"]+\"|\\S+)");

        private readonly TorchServer server;

        public CommandSync(TorchServer server)
        {
            this.server = server;
        }

        public static void SetLoadingTime()
        {
            serverStartedLoading = DateTime.UtcNow;
        }

        public override void Initialize()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.TorchCommand, ProcessTorchCommand);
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

        private void ProcessTorchCommand(Msg Incoming)
        {
            if (!Incoming.GetMessage(out TorchCommandMsg msg))
                return;


            log.Warn($"Received Torch Cmd Request! {msg.TorchCommand}");

            //Invoke nonblocking
            Task.Run(() => RunTorchCommandTask(msg));
            return;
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

        public static void RequestCommands()
        {
            if (!RegionHandler.isSynced)
                return;

            Log.Info("Requesting Sync Queue...", Brushes.Coral);

            /* need to handle this better so the server is paused until everything is processed */
            CommandQueueRequest data = new CommandQueueRequest();
            data.serverStartedLoading = serverStartedLoading;

            Task<CommandQueueRequest> dataRequest = data.DirectSendToController(NexusAPI.Structures.DirectMsgType.CommandQueueRequest, ReceivedMessage);
            dataRequest.Wait();
      

            data = dataRequest.Result;

            if (data == null)
            {
                Log.Fatal("Failed to retrieve data from controller. Data didnt process!");
                return;
            }


            Log.Info("Processing Sync Queue Reply...", Brushes.Coral);

            int count = 0;
            foreach (var item in data.msgQueue)
            {
                if (!NetSubscriber.tryProcessMsg(item))
                {
                    Log.Error("Failed to process message!");
                    continue;
                }

                count++;
            }

            Log.Info($"Processed {count} Sync Items! Server Up-To-Date.", Brushes.SpringGreen);
        }

        public static CommandQueueRequest ReceivedMessage(Msg Received, bool success)
        {

            if (!success)
                return null;

            if (!Received.GetMessage(out CommandQueueRequest msg))
                return null;

            return msg;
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
