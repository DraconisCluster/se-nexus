using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using Sandbox.Game.World;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using VRage.Game;
using VRage.Game.ModAPI;

namespace NGPlugin.SyncComponents.Factions
{
    public class FactionDiscordSync : SyncBase
    {
        public FactionDiscordSync() { }

        public override void Initialize()
        {
            NetRequestReply.TrySubscribe(DirectMsgType.DiscordFactionLink, ReceivedMessage);

            base.Initialize();
        }

        public async Task<bool> ReceivedMessage(Msg Received)
        {
            if (!Received.GetMessage(out FactionDiscordMessage msg))
                return true;

            log.Info($"Received: {msg.MsgType}");
            switch (msg.MsgType)
            {
                case FactionDiscordMessage.MessageType.ChatLinkRequest:
                    ChatLinkRequest(msg);
                    break;

                case FactionDiscordMessage.MessageType.ListMembers:
                    ListMembers(msg);
                    break;

                case FactionDiscordMessage.MessageType.PromoteMember:
                    PromoteMember(msg);
                    break;

                case FactionDiscordMessage.MessageType.DemoteMember:
                    DemoteMember(msg);
                    break;

                case FactionDiscordMessage.MessageType.KickMember:
                    KickMember(msg);
                    break;

                default:
                    log.Fatal("UNKNOWN MESSAGE TYPE Received");
                    break;

            }

            Received.UpdateMessageData(msg);
            return true;
        }

        private void ChatLinkRequest(FactionDiscordMessage msg)
        {
            //Start false
            msg.Success = false;

            long playeridentity = MySession.Static.Players.TryGetIdentityId(msg.SteamID);

            if (playeridentity == 0)
            {
                msg.Response = "Your identity could not be found!";
                return;
            }

            MyFaction playerfac = MySession.Static.Factions.GetPlayerFaction(playeridentity);
            if (playerfac == null)
            {
                msg.Response = "You are not in a faction!";
                return;
            }

            bool isFounder = playerfac.IsFounder(playeridentity);
            if (!isFounder)
            {
                msg.Response = "You are not the founder of the faction!";
                return;
            }

            //Return true to let controller not that it is verified
            msg.Success = isFounder;
            msg.Response = $"Linked [{playerfac.Tag}] {playerfac.Name} faction chat!";
            msg.FactionName = playerfac.Name;
            msg.FactionTag = playerfac.Tag;
            msg.FactionID = playerfac.FactionId;
        }

        private void ListMembers(FactionDiscordMessage msg)
        {
            long playeridentity = MySession.Static.Players.TryGetIdentityId(msg.SteamID);
            if (playeridentity == 0)
            {
                msg.Response = "Your identity could not be found!";
                return;
            }

            MyFaction playerfac = MySession.Static.Factions.GetPlayerFaction(playeridentity);
            if (playerfac == null)
            {
                msg.Response = "You are not in a faction!";
                return;
            }

            StringBuilder sb = new StringBuilder();
            foreach(var player in playerfac.Members)
            {
                sb.AppendLine(GetFriendly(player));
            }

           
            foreach(var player in playerfac.JoinRequests)
            {
                sb.AppendLine(GetFriendly(player, true));
            }

            msg.Response = sb.ToString();
        }

        private void PromoteMember(FactionDiscordMessage msg)
        {
            if (!ValidateModerationAction(msg, out MyFaction faction, out long target))
                return;

            if (faction.Members[target].IsLeader)
            {
                msg.Response = $"{GetName(target)} is already a leader!";
                return;
            }

            ((IMyFactionCollection)MySession.Static.Factions).PromoteMember(faction.FactionId, target);
            msg.Success = true;
            msg.Response = $"Promoted {GetName(target)} to leader!";
        }

        private void DemoteMember(FactionDiscordMessage msg)
        {
            if (!ValidateModerationAction(msg, out MyFaction faction, out long target))
                return;

            if (!faction.Members[target].IsLeader)
            {
                msg.Response = $"{GetName(target)} is not a leader!";
                return;
            }

            ((IMyFactionCollection)MySession.Static.Factions).DemoteMember(faction.FactionId, target);
            msg.Success = true;
            msg.Response = $"Demoted {GetName(target)} to member!";
        }

        private void KickMember(FactionDiscordMessage msg)
        {
            if (!ValidateModerationAction(msg, out MyFaction faction, out long target))
                return;

            ((IMyFactionCollection)MySession.Static.Factions).KickMember(faction.FactionId, target);
            msg.Success = true;
            msg.Response = $"Kicked {GetName(target)} from [{faction.Tag}] {faction.Name}!";
        }

        /// Checks the requester can act on the target. Founder/leaders only; leaders cannot touch other leaders or the founder.
        private bool ValidateModerationAction(FactionDiscordMessage msg, out MyFaction faction, out long target)
        {
            faction = null;
            target = 0;

            long playeridentity = MySession.Static.Players.TryGetIdentityId(msg.SteamID);
            if (playeridentity == 0)
            {
                msg.Response = "Your identity could not be found!";
                return false;
            }

            faction = MySession.Static.Factions.GetPlayerFaction(playeridentity);
            if (faction == null)
            {
                msg.Response = "You are not in a faction!";
                return false;
            }

            if (!faction.Members.TryGetValue(playeridentity, out MyFactionMember requester) || !(requester.IsFounder || requester.IsLeader))
            {
                msg.Response = "You must be a faction leader or founder to do this!";
                return false;
            }

            target = MySession.Static.Players.TryGetIdentityId(msg.TargetSteamID);
            if (target == 0 || !faction.Members.TryGetValue(target, out MyFactionMember targetMember))
            {
                msg.Response = "That player is not a member of your faction!";
                return false;
            }

            if (target == playeridentity)
            {
                msg.Response = "You cannot do this to yourself!";
                return false;
            }

            if (targetMember.IsFounder)
            {
                msg.Response = "You cannot modify the faction founder!";
                return false;
            }

            if (targetMember.IsLeader && !requester.IsFounder)
            {
                msg.Response = "Only the faction founder can modify leaders!";
                return false;
            }

            return true;
        }

        private static string GetName(long identityID)
        {
            MyIdentity id = MySession.Static.Players.TryGetIdentity(identityID);
            return id != null ? id.DisplayName : identityID.ToString();
        }

        private string GetFriendly(KeyValuePair<long, MyFactionMember> player, bool isRequest = false)
        {
            string name = GetName(player.Key);


            if (player.Value.IsFounder)
            {
                return $"{name} - Founder";
            }
            else if (player.Value.IsLeader)
            {
                return $"{name} - Leader";
            }
            else if(!isRequest)
            {
                return $"{name}";
            }
            else
            { 
                //User is an applicant
                return $"{name} - Applicant";
            }
        }
    }
}
