using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using System;
using System.Reflection;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRage.ObjectBuilders;

namespace NGPlugin.SyncComponents.Players
{

    public class ProgressionSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static bool AllowRequest = true;

        private static MethodInfo UnlockResearchMethod;
        private static MethodInfo ShareResearchMethod;
        private static MethodInfo ResetAllResearchMethod;
        private static MethodInfo ResetPlayerResearchMethod;
        private static MethodInfo LockResearchMethod;
        private static MethodInfo RemoveRequiredResearchMethod;
        private static MethodInfo AddRequiredResearchMethod;

        private static MySessionComponentResearch component;

        public override void Started()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.ProgressionSync, ReceivedMessage);
            component = MySession.Static.GetComponent<MySessionComponentResearch>();
            base.Started();
        }

        public override bool ShouldRun()
        {
            return RegionHandler.isSynced;
        }

        public override void Patch(PatchManager patcher)
        {
            UnlockResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "UnlockResearchSuccess");
            ShareResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "ShareResearch");
            ResetAllResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "ResetResearchForAllSync");
            ResetPlayerResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "ResetResearchSync");
            LockResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "LockResearch");

            RemoveRequiredResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "RemoveRequiredResearch");
            AddRequiredResearchMethod = AccessTools.Method(typeof(MySessionComponentResearch), "AddRequiredResearch");


            
            base.Patch(patcher);
        }

        private async void ReceivedMessage(Msg Received)
        {


            if (!Received.GetMessage(out ProgressionMessage msg))
                return;

            //Invokes on main game thread.
            await AsyncInvoke.InvokeAsync(() =>
            {
                AllowRequest = false;

                try
                {

                    switch (msg.type)
                    {
                        case ProgressionMessage.MessageType.UnlockResearch:
                            GameEvents.RaiseStaticEvent(UnlockResearchMethod, msg.identityId, msg.id, msg.unlockerId);
                            break;

                        case ProgressionMessage.MessageType.ShareResearch:
                            GameEvents.RaiseStaticEvent(ShareResearchMethod, msg.identityId, msg.toIdentity);
                            break;

                        case ProgressionMessage.MessageType.ResetAllResearch:
                            ResetAllResearchMethod.Invoke(null, null);
                            break;

                        case ProgressionMessage.MessageType.ResetPlayerResearch:
                            ResetPlayerResearchMethod.Invoke(null, new object[] { msg.identityId });
                            break;

                        case ProgressionMessage.MessageType.LockResearch:
                            LockResearchMethod.Invoke(component, new object[] { msg.characterId, (MyDefinitionId)msg.id });
                            break;

                        case ProgressionMessage.MessageType.RemoveRequiredResearch:
                            RemoveRequiredResearchMethod.Invoke(component, new object[] { (MyDefinitionId)msg.id });
                            break;

                        case ProgressionMessage.MessageType.AddRequiredResearch:
                            AddRequiredResearchMethod.Invoke(component, new object[] { (MyDefinitionId)msg.id });
                            break;


                        default:

                            break;
                    }
                }
                catch (Exception ex)
                {
                    log.Fatal(ex.ToString());
                }
                finally
                {
                   AllowRequest = true;
                }
            });
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "UnlockResearchSuccess")]
        private static void UnlockResearchSuccess(long identityId, SerializableDefinitionId id, long unlockerId)
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.UnlockResearch;
            msg.identityId = identityId;
            msg.unlockerId = unlockerId;
            msg.id = id;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "ShareResearch")]
        private static void ShareResearch(long toIdentity, long fromIdentityId)
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.ShareResearch;
            msg.identityId = fromIdentityId;
            msg.toIdentity = toIdentity;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "ResetResearchForAllSync")]
        private static void ResetResearchForAllSync()
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.ResetAllResearch;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "ResetResearchSync")]
        private static void ResetResearchSync(long identityId)
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.ResetPlayerResearch;
            msg.identityId = identityId;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "LockResearch")]
        private static void LockResearch(long characterId, MyDefinitionId itemId)
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.LockResearch;
            msg.id = itemId;
            msg.characterId = characterId;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "RemoveRequiredResearch")]
        private static void RemoveRequiredResearch(MyDefinitionId itemId)
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.RemoveRequiredResearch;
            msg.id = itemId;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MySessionComponentResearch), "AddRequiredResearch")]
        private static void AddRequiredResearch(MyDefinitionId itemId)
        {
            if (!AllowRequest)
                return;

            ProgressionMessage msg = new ProgressionMessage();
            msg.type = ProgressionMessage.MessageType.AddRequiredResearch;
            msg.id = itemId;
            msg.Publish(NexusAPI.Structures.MessageType.ProgressionSync);
        }
    }

    [ProtoContract]
    public class ProgressionMessage : MessageBase
    {
        public enum MessageType
        {
            UnlockResearch,
            ShareResearch,
            ResetAllResearch,
            ResetPlayerResearch,
            LockResearch,
            RemoveRequiredResearch,
            AddRequiredResearch
        }

        [ProtoMember(1)]
        public MessageType type;

        //Also fromIdentity
        [ProtoMember(10)]
        public long identityId;

        [ProtoMember(12)]
        public SerializableDefinitionId id;

        [ProtoMember(14)]
        public long unlockerId;


        [ProtoMember(16)]
        public long toIdentity;

        [ProtoMember(18)]
        public long characterId;
    }
}
