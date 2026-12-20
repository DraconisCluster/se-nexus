using NexusAPI.Messages;
using NexusAPI.Networking;
using NGPlugin.Config;
using NGPlugin.Messages;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Game.World;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using VRage.Utils;
using NGPlugin.BoundarySystem;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.Scripts
{
    public class ScriptedSpawnSystem : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();



        public override void Started()
        {
            NetRequestReply.TrySubscribe(NexusAPI.Structures.DirectMsgType.ScriptedSpawn, processReqRep);
        }

        //Incoming Spawn Request from other server
        private async Task<bool> processReqRep(Msg received)
        {
            if (!received.GetMessage(out ScriptSpawnMessage msg))
                return false;



            log.Info($"Received spawn request from controller! GridNull: {msg.CompressedPrefabXML == null} - {Thread.CurrentThread == MyUtils.MainThread}");
            if (MySession.Static == null || !MySession.Static.Ready) 
            {
                log.Fatal("Received Spawn request cannot process. Game is not loaded/ready!");
                return false;
            
            }


            if (!await msg.SpawnMessage())
                return false;

            if (Main.Config.debugMode)
                log.Info($"Spawn Successful from server {received.fromServer}");

            ReqRepConfirmationMessage confirmation = new ReqRepConfirmationMessage(true, "Spawn Successful");
            received.UpdateMessageData(confirmation);

            return true;
        }




        public static async Task<bool> LocalSpawnPad(ScriptSpawnMessage SpawnRequest)
        {
            

            if (SpawnRequest.ContainedPlayers.Count == 0)
                return false;

            if (SpawnRequest.ReturnToLastServer)
            {
                //This is sending to the previous server
                PlayerTransportSync.ReturnToLastSector(SpawnRequest.ContainedPlayers);
                GameUtils.ClearSavedCharacters(SpawnRequest.ContainedPlayers);
                return true;
            }

            //If script is empty, we just need to send this player to a server. (No spawn ships/scripts)
            if (string.IsNullOrEmpty(SpawnRequest.ScriptName))
            {

                if (SpawnRequest.ToServerID == RegionHandler.ThisServer.ServerID)
                {
                    Log.Warn("Cannot Direct players to the same server!");
                    return false;
                }

                PlayerTransportSync.SendPlayersTo(SpawnRequest.ContainedPlayers, SpawnRequest.ToServerID);
                GameUtils.ClearSavedCharacters(SpawnRequest.ContainedPlayers);
                return true;
            }
            else
            {
                if (!ScriptCompiler.TryGetScript(SpawnRequest.ScriptName, out CompiledScriptAPI Script))
                {
                    SpawnRequest.NotifyPlayers("Aborting Spawn. Spawn Ship computer malfunction!");
                    Log.Fatal($"Failed to get script of {SpawnRequest.ScriptName}. Is this name correct in the SpawnPad? OR did it fail to compile?");
                    return false;
                }


                //Create serialization for contained players
                foreach (ulong P in SpawnRequest.ContainedPlayers)
                {
                    if (!MySession.Static.Players.TryGetPlayerBySteamId(P, out MyPlayer Player) || Player.IsBot)
                        continue;

                    SpawnRequest.playerOBData.Add(new PlayerItem(Player.Character));
                }

                if (SpawnRequest.playerOBData.Count == 0)
                    return false;

                /* Invoke Origin Server Script */
                if (!InvokeLobbySpawnScript(Script, SpawnRequest))
                    return false;

                /* Grab Prefab From Controller */
                if (!string.IsNullOrEmpty(SpawnRequest.PrefabName))
                {
                    //If prefab we have a prefab, request from controller
                    RequestPrefabMessage prefabMsg = new RequestPrefabMessage(SpawnRequest.PrefabName);
                    prefabMsg = await prefabMsg.DirectSendToController(NexusAPI.Structures.DirectMsgType.PrefabRequest, receivedMessage);

                    if (prefabMsg == null || prefabMsg.CompressedPrefabXML.Length == 0)
                    {
                        SpawnRequest.NotifyPlayers($"Aborting Spawn. SpawnShip stuck in Space Dock.");
                        Log.Error("Failed to acquire prefab from controller. Check torch and controller logs for more info");
                        return false;
                    }

                    SpawnRequest.CompressedPrefabXML = prefabMsg.CompressedPrefabXML;
                }


                //Make sure to check if the target server is this server
                if (SpawnRequest.ToServerID == RegionHandler.ThisServer.ServerID)
                {
                    await SpawnRequest.SpawnMessage();
                   

                    return true;
                }

                OnlineServerSync onlineSync = SyncBase.GetSync<OnlineServerSync>();
                if (!onlineSync.TryJoin(SpawnRequest.ToServerID, SpawnRequest.ContainedPlayers.First(), out OnlineServerSync.FailedJoinMessage msg))
                {
                    SpawnRequest.NotifyPlayers($"Unable to spawn! Reason: {msg}");
                    return false;
                }

                if (!RegionHandler.TryGetServer(SpawnRequest.ToServerID, out ServerAPI api))
                {
                    SpawnRequest.NotifyPlayers($"Aborting Spawn. Navigation systems failed to find target system.");
                    Log.Fatal($"Failed to find a target server of ID {SpawnRequest.ToServerID}");
                    return false;
                }

                ReqRepConfirmationMessage response = await SpawnRequest.DirectSendToServer<ReqRepConfirmationMessage>(NexusAPI.Structures.DirectMsgType.ScriptedSpawn, ProcessReply, api);
                if (response == null || response.MessageProcessed == false)
                {
                    SpawnRequest.NotifyPlayers($"Spawn Failed. SpawnShip lost after departure");
                    Log.Fatal($"Failed to verify SpawnShip spawned. Spawn Aborted");
                    return false;
                }

            }

            //Following lines should only be invoked if player is being transporter to another server. If this server is outside of the cluster... may need to add further checks
            PlayerTransportSync.SendPlayersTo(SpawnRequest.ContainedPlayers, SpawnRequest.ToServerID);
            GameUtils.ClearSavedCharacters(SpawnRequest.ContainedPlayers);
            return true;
        }

        public static RequestPrefabMessage receivedMessage(Msg received, bool success)
        {

            if (!success)
                return null;

            if (!received.GetMessage(out RequestPrefabMessage msg))
                return null;

            return msg;
        }

        private static ReqRepConfirmationMessage ProcessReply(Msg received, bool success)
        {
            if (received == null || !received.GetMessage(out ReqRepConfirmationMessage msg))
                return null;

            return msg;
        }



        private static bool InvokeLobbySpawnScript(CompiledScriptAPI Script, ScriptSpawnMessage customData)
        {
           return Script.CompiledObject.OutboundSpawnpad(customData);
        }
    }
}
