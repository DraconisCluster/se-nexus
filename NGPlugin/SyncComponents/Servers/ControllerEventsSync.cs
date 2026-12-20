using HarmonyLib;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NLog;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using Sandbox.Game.World;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static NexusAPI.Messages.HealthCheckMsg;

namespace NGPlugin.SyncComponents.Servers
{
    public class ControllerEventsSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public override bool ShouldRun()
        {
            return RegionHandler.isSynced;
        }

        public override void Initialize()
        {
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.HealthCheck, HealthCheckMsg_Processing);
            base.Initialize();
        }

        private static async Task<bool> HealthCheckMsg_Processing(Msg Message)
        {


            if (!Message.GetMessage(out HealthCheckMsg msg))
                return false;



            //Check identities
            List<IdentityHealth> allIdeantities = new List<IdentityHealth>();
            foreach(var identity in MySession.Static.Players.GetAllIdentities())
            {
                IdentityHealth newId = new IdentityHealth();
                newId.Identity = identity.IdentityId;

             
                newId.SteamID = MySession.Static.Players.TryGetSteamId(newId.Identity);
                newId.Name = identity.DisplayName;
                newId.IsNPC = MySession.Static.Players.IdentityIsNpc(newId.Identity);

                allIdeantities.Add(newId);
            }

            //Check factions
            List<FactionHealth> allFactions = new List<FactionHealth>();
            foreach (var faction in MySession.Static.Factions)
            {
                FactionHealth newFaction = new FactionHealth();
                newFaction.FactionID = faction.Key;

                newFaction.FounderId = faction.Value.FounderId;
                newFaction.Tag = faction.Value.Tag;
                newFaction.members = faction.Value.Members.Keys.ToList();
                newFaction.AutoAcceptMembers = faction.Value.AutoAcceptMember;
                newFaction.AutoAcceptPeace = faction.Value.AutoAcceptPeace;

                allFactions.Add(newFaction);
            }

            //Check Economy
            List<EconHealth> allEconomy = new List<EconHealth>();
            foreach (var econ in (Dictionary<long, MyAccount>)AccessTools.Field(typeof(MyBankingSystem), "m_accounts").GetValue(MyBankingSystem.Static))
            {
                EconHealth newEcon = new EconHealth();
                newEcon.AccountID = econ.Key;
                newEcon.Balance = econ.Value.Balance;

                allEconomy.Add(newEcon);
            }


 


            msg.factionsHealth = allFactions;
            msg.identityHealths = allIdeantities;
            msg.economyHealth = allEconomy;



            Message.UpdateMessageData(msg);
            return true;
        }

    }
}
