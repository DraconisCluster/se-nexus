using NexusAPI.Networking;
using Sandbox.ModAPI;

namespace NGPlugin.API
{
    public class ModAPISync : SyncBase
    {
        /* Basically this class is an inter-server relay for the base game mod messages
         * 
         * 
         */

        public override void Started()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ModAPISync, ProcessIncomingModMessage);
        }

        public void ProcessIncomingModMessage(Msg Incoming)
        {
            if(!Incoming.GetMessage<ModAPIMsg>(out ModAPIMsg msg))
                return;

           
            MyAPIGateway.Utilities.SendModMessage(msg.targetModMessageID, Incoming.Data);

        }

        public void SendDiscordChatMsg()
        {

        }
    }
}
