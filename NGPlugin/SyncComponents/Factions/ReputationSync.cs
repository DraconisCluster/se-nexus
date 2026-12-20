using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using System;
using System.Reflection;
using Torch.Managers.PatchManager;
using VRage.Game.ModAPI;

namespace NGPlugin.SyncComponents.Factions
{
    public class ReputationSync : SyncBase
    {
        //positive reputation between players 


        private static readonly Logger Log = LogManager.GetCurrentClassLogger();


        private static MethodInfo changeRepBetweenFactions;
        private static MethodInfo changeRepWithPlayer;


        private static bool AllowRequest = true;
        public override void Started()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ReputationSync, ReceivedMessage);
            base.Started();
        }

        public override bool ShouldRun()
        {
            return RegionHandler.isSynced;
        }

        private async void ReceivedMessage(Msg Received)
        {
            if (!Received.GetMessage(out ReputationSyncMessage msg))
                return;

           
            await AsyncInvoke.InvokeAsync(() =>
            {
                AllowRequest = false;

                try
                {
                    switch (msg.MessageType)
                    {
                        case ReputationSyncMessage.ReputationMessageType.ChangeRepWithPlayer:
                            changeRepWithPlayer.Invoke(MySession.Static.Factions, new object[] { msg.fromPlayerID, msg.ToFactionID, msg.Reputation, msg.ReputationChangeReason });
                            break;

                        case ReputationSyncMessage.ReputationMessageType.ChangeRepBetweenFactions:
                            changeRepBetweenFactions.Invoke(MySession.Static.Factions, new object[] { msg.FromFactionID, msg.ToFactionID, msg.Reputation });
                            break;

                        default:
                            Log.Fatal("NO MESSAGE TYE DEFINED");
                            break;
                    }
                   

                    AllowRequest = true;
                }
                catch (Exception ex)
                {
                    log.Fatal(ex.ToString());
                }
            });


        }


        public override void Patch(PatchManager patcher)
        {
            changeRepBetweenFactions = AccessTools.Method(typeof(MyFactionCollection), "ChangeReputationBetweenFactions");
            changeRepWithPlayer = AccessTools.Method(typeof(MyFactionCollection), "ChangeReputationWithPlayer");

            base.Patch(patcher);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "ChangeReputationWithPlayer")]
        private static void ChangeRepWithPlayer(long fromPlayerId, long toFactionId, int reputation, ReputationChangeReason reason)
        {
            if (!AllowRequest)
                return;

            if(Main.Config.debugMode)
                Log.Info($"ChangePlayerRep: {fromPlayerId} - {toFactionId} - {reputation} \n");


            ReputationSyncMessage.ChangeRepWithPlayer(fromPlayerId, toFactionId, reputation, reason);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "ChangeReputationBetweenFactions")]
        private static void ChangeRepBetweenFactions(long fromFactionId, long toFactionId, int reputation)
        {
            if (!AllowRequest)
                return;


            if (Main.Config.debugMode)
                Log.Info($"ChangeFactionRep: {fromFactionId} - {toFactionId} - {reputation}");

            ReputationSyncMessage.ChangeRepBetweenFactions(fromFactionId, toFactionId, reputation);
        }
    }




    [ProtoContract]
    public class ReputationSyncMessage : MessageBase
    {

        public ReputationSyncMessage() { }

        public enum ReputationMessageType
        {
            ChangeRepBetweenFactions,
            ChangeRepWithPlayer,
        }

        [ProtoMember(1)]
        public long FromFactionID;
        [ProtoMember(2)]
        public long ToFactionID;


        [ProtoMember(3)]
        public int Reputation;


        [ProtoMember(5)]
        public long fromPlayerID;

        [ProtoMember(9)]
        public ReputationChangeReason ReputationChangeReason;

        [ProtoMember(20)]
        public ReputationMessageType MessageType;


        public static void ChangeRepWithPlayer(long fromPlayerId, long toFactionId, int reputation, ReputationChangeReason reason)
        {
            ReputationSyncMessage msg = new ReputationSyncMessage();
            msg.MessageType = ReputationMessageType.ChangeRepWithPlayer;
            msg.fromPlayerID = fromPlayerId;
            msg.ToFactionID = toFactionId;
            msg.Reputation = reputation;
            msg.Publish(NexusAPI.Structures.MessageType.ReputationSync);

        }

        public static void ChangeRepBetweenFactions(long fromFactionId, long toFactionId, int reputation)
        {
            ReputationSyncMessage msg = new ReputationSyncMessage();
            msg.MessageType = ReputationMessageType.ChangeRepBetweenFactions;
            msg.FromFactionID = fromFactionId;
            msg.ToFactionID = toFactionId;
            msg.Reputation = reputation;
            msg.Publish(NexusAPI.Structures.MessageType.ReputationSync);

        }
    }
}
