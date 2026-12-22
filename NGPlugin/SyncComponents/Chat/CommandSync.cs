using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NLog;
using System;
using System.Threading.Tasks;
using System.Windows.Media;

namespace NGPlugin.SyncComponents.Chat
{
    /// <summary>
    /// Runs commands sent from the controller. RunTorchCommandTask is implemented per server host:
    /// CommandSync.Torch.cs here, and CommandSync.Magnetar.cs in the NgPlugin.Magnetar project.
    /// </summary>
    public partial class CommandSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static DateTime serverStartedLoading;

        public static void SetLoadingTime()
        {
            serverStartedLoading = DateTime.UtcNow;
        }

        public override void Initialize()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.TorchCommand, ProcessTorchCommand);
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
}
