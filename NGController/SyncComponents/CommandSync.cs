using NexusAPI.Messages;
using NexusAPI.Networking;
using NGController.Services;
using NLog;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NGController.SyncComponents
{
    public class CommandSync : ControllerServiceAPI
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static ConcurrentQueue<Msg> allMsgs = new ConcurrentQueue<Msg>();


        public CommandSync() { }

        public override void StartNetworking()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.IdentitySync, ReceivedMsg);
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.FactionSync, ReceivedMsg);
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.EconSync, ReceivedMsg);
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ReputationSync, ReceivedMsg);
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ProgressionSync, ReceivedMsg);
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.CommandQueueRequest, Received);

            Log.Info("STARTED COMMAND SYNC");
            base.StartNetworking();
        }

        private async Task<bool> Received(Msg Received)
        {

            Log.Info($"Received command request");
            if (!Received.GetMessage(out CommandQueueRequest msg))
                return false;


            List<Msg> msgs = new List<Msg>();
            foreach(var item in allMsgs)
            {
                msgs.Add(item);
            }

            Log.Info($"Sending {msgs.Count} messages to {Received.fromServer}");
            msg.msgQueue = msgs;
            Received.UpdateMessageData(msg);
            return true;
        }

        private void ReceivedMsg(Msg Received)
        {
            allMsgs.Enqueue(Received);
            Log.Info($"queuing message {Received.GetType()}");
        }

        






    }
}
