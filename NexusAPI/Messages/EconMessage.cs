using NexusAPI.Networking;
using NLog;
using ProtoBuf;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class EconMessage : MessageBase
    {
        public enum EconType
        {
            CreateAccount,
            RemoveAccount,
            ChangeBalanceInternal,
            TransferInternal
        }

        [ProtoIgnore]
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        [ProtoMember(1)]
        public long AccountID { get; set; }

        [ProtoMember(2)]
        public EconType MessageType { get; set; }

        [ProtoMember(3)]
        public long ChangedAmount { get; set; }


        [ProtoMember(4)]
        public long AccountBalance { get; set; }


        /* SendTransfer */

        [ProtoMember(20)]
        public long ToAccount { get; set; }


        public static void SendNewAccountCreated(long ownerIdentifier, long startingBalance)
        {
            EconMessage msg = new EconMessage();
            msg.MessageType = EconType.CreateAccount;
            msg.AccountID = ownerIdentifier;
            msg.ChangedAmount = startingBalance;

            msg.Publish(Structures.MessageType.EconSync);
        }

        public static void SendAccountRemoved(long ownerIdentifier)
        {
            EconMessage msg = new EconMessage();
            msg.MessageType = EconType.RemoveAccount;
            msg.AccountID = ownerIdentifier;
            msg.Publish(Structures.MessageType.EconSync);
        }

        public static void SendBalanceChangeInternal(long identifierId, long amount, long toAccBalance)
        {
            EconMessage msg = new EconMessage();
            msg.MessageType = EconType.ChangeBalanceInternal;
            msg.AccountID = identifierId;
            msg.ChangedAmount = amount;
            msg.AccountBalance = toAccBalance;
            msg.Publish(Structures.MessageType.EconSync);
        }

        public static void SendTransferInternal(long fromIdentifier, long toIdentifier, long amount, long fromAmmountTotal, long toAmmountTotal)
        {
            EconMessage msg = new EconMessage();
            msg.MessageType = EconType.TransferInternal;
            msg.AccountID = fromIdentifier;
            msg.ToAccount = toIdentifier;
            msg.ChangedAmount = amount;
            msg.AccountBalance= toAmmountTotal;
            msg.Publish(Structures.MessageType.EconSync);
        }


    }
}
