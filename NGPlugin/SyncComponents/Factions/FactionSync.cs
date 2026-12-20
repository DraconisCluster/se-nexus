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
using System.Linq;
using System.Reflection;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;
using static Sandbox.Game.Multiplayer.MyFactionCollection;

namespace NGPlugin.SyncComponents.Factions
{
    public class FactionSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static bool allowRequest = true;

        private static MethodInfo addFactionInternal;
        private static MethodInfo afterFactionCreated;
        private static MethodInfo autoAcceptCrap;
        private static MethodInfo factionStateChangeSuccess;
        private static MethodInfo factionEditSuccess;
        private static MethodInfo addDiscoveredFaction;
        private static MethodInfo createFactionSuccess;

        public static bool ignoreDiscoveredFaction;

        public FactionSync() { }

        public override void Initialize()
        {

            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.FactionSync, messageReceived);

            base.Initialize();
        }

        public override bool ShouldRun()
        {
            return RegionHandler.isSynced;
        }

        public override void Patch(PatchManager patcher)
        {
            addFactionInternal = AccessTools.Method(typeof(MyFactionCollection), "Add", new Type[] { typeof(MyFaction) });
            afterFactionCreated = AccessTools.Method(typeof(MyFactionCollection), "AfterFactionCreated");
            autoAcceptCrap = AccessTools.Method(typeof(MyFactionCollection), "ChangeAutoAcceptSuccess");
            factionStateChangeSuccess = AccessTools.Method(typeof(MyFactionCollection), "FactionStateChangeSuccess");
            factionEditSuccess = AccessTools.Method(typeof(MyFactionCollection), "EditFactionSuccess");
            addDiscoveredFaction = AccessTools.Method(typeof(MyFactionCollection), "AddDiscoveredFaction");
            createFactionSuccess = AccessTools.Method(typeof(MyFactionCollection), "CreateFactionSuccess");

            base.Patch(patcher);
        }


        private static void messageReceived(Msg Message)
        {
            if (!Message.GetMessage(out FactionSyncMessage msg))
                return;


            AsyncInvoke.InvokeAsync(() =>
            {
                allowRequest = false;

                if (Main.Config.debugMode)
                    Log.Info($"Received faction msg: {msg.messsageType}", Brushes.Coral);

                try
                {

                    switch (msg.messsageType)
                    {
                        case FactionSyncMessage.MessageType.FactionCreated:
                            CreateFactionFromMsg(msg.factionMsg);
                            break;

                        case FactionSyncMessage.MessageType.AutoAcceptChanged:
                            GameEvents.RaiseStaticEvent<long, bool, bool>(autoAcceptCrap, msg.FactionID, msg.autoAcceptMember, msg.autoAcceptPeace);
                            break;

                        case FactionSyncMessage.MessageType.FactionStateChanged:
                            GameEvents.RaiseStaticEvent<MyFactionStateChange, long, long, long, long>(factionStateChangeSuccess, msg.changeEnum, msg.fromFactionId, msg.toFactionId, msg.playerId, msg.senderID);
                            break;

                        case FactionSyncMessage.MessageType.FactionEdit:
                            GameEvents.RaiseStaticEvent<MyFactionCollection.AddFactionMsg, long>(factionEditSuccess, msg.factionMsg, msg.senderID);
                            break;

                        case FactionSyncMessage.MessageType.DiscoveredFaction:
                            addDiscoveredFaction.Invoke(MySession.Static.Factions, new object[] { new MyPlayer.PlayerId(msg.steamID, msg.serialID), msg.FactionID, msg.triggerEvent });
                            break;

                        case FactionSyncMessage.MessageType.ComputeDefaultFactions:

                            MyPlayer.PlayerId playerId = new MyPlayer.PlayerId(msg.steamID, msg.serialID);
                            MySession.Static.Factions.CompatDefaultFactions(playerId);
                            break;


                        default:
                            break;
                    }
                }
                catch (Exception e)
                {
                    Log.Fatal(e);
                }


                allowRequest = true;

            });

        }

        private static void CreateFactionFromMsg(AddFactionMsg fac)
        {

            IMyFaction myFaction = MySession.Static.Factions.TryGetFactionById(fac.FactionId);

            if (Main.Config.debugMode)
                Log.Error($"{fac.FactionId} -> Null:{myFaction == null} TotalFactions:{MySession.Static.Factions.Count()}");


            if (myFaction != null)
            {
                if (myFaction.Tag == fac.FactionTag)
                {
                    if (Main.Config.debugMode)
                        Log.Info($"CreateFaction Msg Verified {myFaction.Tag}:{myFaction.Name}:{myFaction.FactionId} already exists!", Brushes.SpringGreen);
                }
                else
                {
                    Log.Fatal($"Faction {myFaction.Tag}:{myFaction.Name}:{myFaction.FactionId} already exists and doesnt match faction tags! Received: {fac.FactionTag}:{fac.FactionName}:{fac.FactionId}. Server is Desynced!");
                }

                return;
            }

            string icon = string.Empty;
            WorkshopId? iconWorkshopId = null;
            if (fac.FactionIconGroupId.HasValue)
            {
                bool result = MyFactionCollection.CanPlayerUseFactionIcon(fac.FactionIconGroupId.Value, fac.FactionIconId, fac.FounderId, out icon, out iconWorkshopId);
                if (!result)
                {
                    Log.Fatal($"Faction Icon {fac.FactionIconGroupId.Value.ToString()} for {fac.FactionName} - {fac.FactionId} could not be found or player has no access to it. Using default icon.");
                    fac.FactionIconGroupId = null;
                    fac.FactionIconId = 0;
                }
            }

            addFactionInternal.Invoke(MySession.Static.Factions, new object[] { new MyFaction(fac.FactionId, fac.FactionTag, fac.FactionName, fac.FactionDescription, fac.FactionPrivateInfo, fac.FounderId, fac.Type, (Vector3)fac.FactionColor, (Vector3)fac.FactionIconColor, icon, iconWorkshopId, fac.FactionScore) });
            afterFactionCreated.Invoke(null, new object[] { fac.FounderId, fac.FactionId });
            MySession.Static.Factions.AddPlayerToFaction(fac.FounderId, fac.FactionId);

            GameEvents.RaiseStaticEvent(createFactionSuccess, fac);

            if (Main.Config.debugMode)
                Log.Warn($"Faction {fac.FactionName} - {fac.FactionId} created!");
        }



        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "FactionStateChangeSuccess")]
        private static void FactionStateChange(MyFactionStateChange action, long fromFactionId, long toFactionId, long playerId, long senderId)
        {
            if (!allowRequest)
                return;

            if (Main.Config.debugMode)
                Log.Info($"FactionStateChanged: {action} - f: {fromFactionId} t: {toFactionId} - tp: {playerId} fp: {senderId}");

            FactionSyncMessage.SendFactionChange(action, fromFactionId, toFactionId, playerId, senderId);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "CreateFactionInternal", new Type[]{ typeof(long), typeof(long), typeof(string), typeof(string), typeof(string), typeof(string), typeof(string), typeof(Vector3), typeof(Vector3), typeof(SerializableDefinitionId), typeof(int), typeof(int) })]
        private static void FactionCreatedFinished(bool __result, long founderId, long factionId, string factionTag, string factionName, string factionDescription, string factionPrivateInfo, string type, Vector3 factionColor, Vector3? factionIconColor = null, SerializableDefinitionId? factionIconGroupId = null, int factionIconId = 0, int factionScore = 0)
        {
            //Faction created
            if (!allowRequest || !__result)
                return;



            AddFactionMsg arg = default(AddFactionMsg);
            arg.FactionId = factionId;
            arg.FounderId = founderId;
            arg.FactionTag = factionTag;
            arg.FactionName = factionName;
            arg.FactionDescription = factionDescription;
            arg.FactionPrivateInfo = factionPrivateInfo;
            arg.CreateFromDefinition = false;
            arg.FactionColor = factionColor;
            arg.FactionIconColor = (SerializableVector3)factionIconColor;
            arg.Type = type;
            arg.FactionIconGroupId = factionIconGroupId;
            arg.FactionIconId = factionIconId;
            arg.FactionScore = factionScore;

            if (Main.Config.debugMode)
                Log.Error($"FactionCreated: {arg.FactionId} {arg.FactionTag} - Founder: {arg.FounderId}");
            FactionSyncMessage.SendFactionCreated(arg);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "ChangeAutoAcceptSuccess")]
        private static void ChangeAutoAccept(long factionId, bool autoAcceptMember, bool autoAcceptPeace)
        {
            //Faction created
            if (!allowRequest)
                return;

            if (Main.Config.debugMode)
                Log.Error($"ChangeAutoAccept: {factionId} Member: {autoAcceptMember} Peace: {autoAcceptPeace}");
            FactionSyncMessage.SendChangeAutoAccepts(factionId, autoAcceptMember, autoAcceptPeace);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "EditFactionSuccess")]
        private static void EditFactionSuccess(MyFactionCollection.AddFactionMsg msgEdit, long senderId)
        {
            //Faction created
            if (!allowRequest)
                return;

            if (Main.Config.debugMode)
                Log.Error($"Faction Edit: {msgEdit.FactionId} Sender: {senderId}");
            FactionSyncMessage.EditFactionChange(msgEdit, senderId);
        }



        private static bool ignoreAddDiscoveredFaction = false;



        [PatchPrefix]
        [PatchAttribute(typeof(MyFactionCollection), "CompatDefaultFactions")]
        private static void ComputeDefaultFactions_PRE(MyPlayer.PlayerId? playerId = null)
        {
            ignoreAddDiscoveredFaction = true;

        }


        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "CompatDefaultFactions")]
        private static void ComputeDefaultFactions_POST(MyPlayer.PlayerId? playerId = null)
        {
            if (!allowRequest || !playerId.HasValue || playerId.Value.SteamId == Sync.MyId)
                return;

            if(Main.Config.debugMode)
                Log.Info($"CompatDefaultFactions: {playerId.Value.SteamId} - {playerId.Value.SerialId}");

            FactionSyncMessage.ComputeDefaultFactions(playerId.Value);
            ignoreAddDiscoveredFaction = false;
        }


        [PatchPostfix]
        [PatchAttribute(typeof(MyFactionCollection), "AddDiscoveredFaction")]
        private static void AddDiscoveredFaction(MyPlayer.PlayerId playerId, long factionId, bool triggerEvent = true)
        {
            //Faction created
            if (!allowRequest || ignoreAddDiscoveredFaction || playerId.SteamId == Sync.MyId)
                return;

            if (Main.Config.debugMode)
                Log.Error($"Add Discovered faction: {factionId} for Player: {playerId.SteamId}");

            FactionSyncMessage.AddDiscoveredFaction(playerId, factionId, triggerEvent);
        }

    }

    [ProtoContract]
    public class FactionSyncMessage : MessageBase
    {
        public enum MessageType
        {
            FactionCreated,
            FactionStateChanged,
            DiscoveredFaction,
            AdjustPlayerReputation,
            AutoAcceptChanged,
            FactionEdit,
            ComputeDefaultFactions
        }


        [ProtoMember(1)]
        public MessageType messsageType;

        [ProtoMember(2)]
        public long FactionID;

        [ProtoMember(3)]
        public long FactionFounderID;

        [ProtoMember(5)]
        public AddFactionMsg factionMsg;



        [ProtoMember(10)]
        public bool autoAcceptMember;

        [ProtoMember(15)]
        public bool autoAcceptPeace;


        [ProtoMember(30)]
        public MyFactionStateChange changeEnum;

        [ProtoMember(35)]
        public long fromFactionId;

        [ProtoMember(40)]
        public long toFactionId;

        [ProtoMember(45)]
        public long playerId;

        [ProtoMember(50)]
        public long senderID;


        [ProtoMember(55)]
        public ulong steamID;

        [ProtoMember(60)]
        public int serialID;

        [ProtoMember(65)]
        public bool triggerEvent;


        public static void SendFactionCreated(AddFactionMsg myFaction)
        {
            FactionSyncMessage newFaction = new FactionSyncMessage();
            newFaction.messsageType = MessageType.FactionCreated;
            newFaction.FactionID = myFaction.FactionId;
            newFaction.factionMsg = myFaction;
            newFaction.FactionFounderID = myFaction.FounderId;

            newFaction.Publish(NexusAPI.Structures.MessageType.FactionSync);
        }

        public static void SendChangeAutoAccepts(long factionId, bool autoAcceptMember, bool autoAcceptPeace)
        {
            FactionSyncMessage newFaction = new FactionSyncMessage();
            newFaction.messsageType = MessageType.AutoAcceptChanged;
            newFaction.FactionID = factionId;
            newFaction.autoAcceptMember = autoAcceptMember;
            newFaction.autoAcceptPeace = autoAcceptPeace;

            newFaction.Publish(NexusAPI.Structures.MessageType.FactionSync);
        }

        public static void SendFactionChange(MyFactionStateChange action, long fromFactionId, long toFactionId, long playerId, long senderId)
        {
            FactionSyncMessage newFaction = new FactionSyncMessage();
            newFaction.messsageType = MessageType.FactionStateChanged;
            newFaction.changeEnum = action;
            newFaction.fromFactionId = fromFactionId;
            newFaction.toFactionId = toFactionId;
            newFaction.playerId = playerId;
            newFaction.senderID = senderId;

            newFaction.Publish(NexusAPI.Structures.MessageType.FactionSync);
        }

        public static void EditFactionChange(MyFactionCollection.AddFactionMsg msgEdit, long senderId)
        {
            FactionSyncMessage newFaction = new FactionSyncMessage();
            newFaction.messsageType = MessageType.FactionEdit;
            newFaction.factionMsg = msgEdit;
            newFaction.senderID = senderId;

            newFaction.Publish(NexusAPI.Structures.MessageType.FactionSync);
        }

        public static void AddDiscoveredFaction(MyPlayer.PlayerId playerId, long factionId, bool triggerEvent = true)
        {
            FactionSyncMessage newFaction = new FactionSyncMessage();
            newFaction.messsageType = MessageType.DiscoveredFaction;
            newFaction.steamID = playerId.SteamId;
            newFaction.serialID = playerId.SerialId;
            newFaction.FactionID = factionId;
            newFaction.triggerEvent = triggerEvent;

            newFaction.Publish(NexusAPI.Structures.MessageType.FactionSync);
        }


        public static void ComputeDefaultFactions(MyPlayer.PlayerId playerId)
        {
            FactionSyncMessage newFaction = new FactionSyncMessage();
            newFaction.messsageType = MessageType.ComputeDefaultFactions;
            newFaction.steamID = playerId.SteamId;
            newFaction.serialID = playerId.SerialId;

            newFaction.Publish(NexusAPI.Structures.MessageType.FactionSync);
        }


    }
}
