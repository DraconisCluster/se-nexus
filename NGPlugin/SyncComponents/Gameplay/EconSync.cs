using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using System;
using System.Reflection;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using static NexusAPI.Messages.EconMessage;

namespace NGPlugin.SyncComponents.Gameplay
{
    public class EconSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static bool AllowCommand = true;
        private MethodInfo transferInternal;
        private MethodInfo transferBroadcast;

        public override void Initialize()
        {
            NetSubscriber.TrySubscribe(NexusAPI.Structures.MessageType.EconSync, ReceivedEconSync);
            base.Initialize();
        }

        public override bool ShouldRun()
        {
            return RegionHandler.isSynced;
        }

        public override void Patch(PatchManager patcher)
        {
            transferInternal = AccessTools.Method(typeof(MyBankingSystem), "Transfer_Internal");
            transferBroadcast = AccessTools.Method(typeof(MyBankingSystem), "RequestTransfer_BroadcastToClients");
            base.Patch(patcher);
        }

        private async void ReceivedEconSync(Msg Received)
        {
            if (!Received.GetMessage(out EconMessage msg))
                return;


            await AsyncInvoke.InvokeAsync(() => { ProcessMsg(msg); });
        }


        private void ProcessMsg(EconMessage msg)
        {
            AllowCommand = false;
            switch (msg.MessageType)
            {
                case EconType.CreateAccount:
                    ProcessAccountCreated(msg);
                    break;

                case EconType.RemoveAccount:
                    ProcessAccountRemoved(msg);
                    break;

                case EconType.ChangeBalanceInternal:
                    ProcessBalanceChanged(msg);
                    break;

                case EconType.TransferInternal:
                    ProcessBalanceTransfer(msg);
                    break;
            }
            AllowCommand = true;
        }

        private void ProcessAccountCreated(EconMessage msg)
        {
            MyBankingSystem.Static.CreateAccount(msg.AccountID, msg.ChangedAmount);
        }

        private void ProcessAccountRemoved(EconMessage msg)
        {
            if (!MyBankingSystem.Static.RemoveAccount(msg.AccountID))
            {
                Log.Warn("Cannot Remove account! Does this account exist??");
            }
        }

        private void ProcessBalanceChanged(EconMessage msg)
        {
            //We need to make sure the balance on this server matches the one we Received
            long previousBal = MyBankingSystem.GetBalance(msg.AccountID);
            

            long delta = msg.AccountBalance - previousBal;
            bool result = MyBankingSystem.ChangeBalance(msg.AccountID, delta);


            if(Main.Config.debugMode)
                log.Info($"Balance Changed? ({result}) {msg.AccountID} : {previousBal} -> {msg.AccountBalance}", Brushes.Coral);
        }

        private void ProcessBalanceTransfer(EconMessage msg)
        {
            object[] Input = new object[] { msg.AccountID, msg.ToAccount, msg.ChangedAmount, false, null, null };
            bool Result = (bool)transferInternal.Invoke(MyBankingSystem.Static, Input);

            if (Result)
            {
                MyAccount FromAccount = (MyAccount)Input[4];
                MyAccount TargetAccount = (MyAccount)Input[5];
                GameEvents.RaiseStaticEvent<long, long, long, long, long>(transferBroadcast, msg.AccountID, msg.ToAccount, msg.ChangedAmount, FromAccount.Balance, TargetAccount.Balance);
            }
            else
            {
                log.Fatal("Failed to transfer balance internal!");
            }
        }







        [PatchPostfix]
        [PatchAttribute(typeof(MyBankingSystem), "CreateAccount", new Type[] { typeof(long), typeof(long) })]
        public static void NewAccountCreated(long ownerIdentifier, long startingBalance)
        {
            if (!AllowCommand)
                return;

            EconMessage.SendNewAccountCreated(ownerIdentifier, startingBalance);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyBankingSystem), "RemoveAccount", new Type[] { typeof(long) })]
        public static void AccountRemoved(bool __result, long ownerIdentifier)
        {
            if (!AllowCommand || !__result)
                return;

            EconMessage.SendAccountRemoved(ownerIdentifier);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyBankingSystem), "ChangeBalanceInternal")]
        public static void ChangeBalanceInternal(bool __result, long identifierId, long amount, MyAccount ToAccount)
        {
            if (!AllowCommand || !__result)
                return;

            EconMessage.SendBalanceChangeInternal(identifierId, amount, ToAccount.Balance);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MyBankingSystem), "Transfer_Internal")]
        public static void TransferBalanceInternal(bool __result, long fromIdentifier, long toIdentifier, long amount, bool validate, MyAccount fromAccount, MyAccount ToAccount)
        {
            if (!AllowCommand || !__result)
                return;

            EconMessage.SendTransferInternal(fromIdentifier, toIdentifier, amount, fromAccount.Balance, ToAccount.Balance);
        }
    }
}
