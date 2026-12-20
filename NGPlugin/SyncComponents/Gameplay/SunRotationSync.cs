using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Game.World;
using System;
using System.Reflection;
using Torch.Managers.PatchManager;
using static NexusAPI.Messages.SunRotationMessage;

namespace NGPlugin.SyncComponents.Gameplay
{
    public class SunRotationSync : SyncBase
    {
        private static Type TODHelper = Type.GetType("Sandbox.Game.WorldEnvironment.MyTimeOfDayHelper, Sandbox.Game");
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private MethodInfo ClientTimeUpdate;

        //Only run if this is a synced and sectored instance

        //IF Admin changes time offset, set value to controller
        public override bool ShouldRun()
        {
            return RegionHandler.ThisServer.SectorType == NexusAPI.ConfigAPI.ServerType.SyncedSectored;
        }

        public override void Patch(PatchManager patcher)
        {
            ClientTimeUpdate = TODHelper.GetMethod("UpdateTimeOfDayClient", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);


            base.Patch(patcher);
        }


        public override void Stop()
        {
            NetSubscriber.tryUnsubscribe(NexusAPI.Structures.MessageType.SunRotationSync, messageReceived);
        }


        public override void Started()
        {

            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.SunRotationSync, messageReceived);
            base.Started();
        }

        private void messageReceived(Msg Received)
        {
            if (!Received.GetMessage(out SunRotationMessage msg))
                return;

            SunTime current = msg.ConfigGroupTime.Find(x => x.groupID == RegionHandler.ThisServer.SelectedConfigGroup);
            if(current.groupID == 0)
                return;

            MySession.Static.ElapsedGameTime = new TimeSpan(0, 0, (int)(current.DayTick));
            GameEvents.RaiseStaticEvent<long, float>(ClientTimeUpdate, MySession.Static.ElapsedGameTime.Ticks, current.DayTick / 60);
        }
    }
}
