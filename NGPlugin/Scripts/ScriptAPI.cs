using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Config;
using NGPlugin.Messages;
using Sandbox.Game.Entities;
using SpaceEngineers.Game.Entities.Blocks;
using System.Collections.Generic;
using System.Threading.Tasks;
using VRageMath;

namespace NGPlugin.Scripts
{
    public class ScriptAPI
    {


        //Discord Link stuff
        public virtual bool DiscordLink(ulong steamID, ulong discordID)
        {
            return true;
        }

        /// <summary>
        /// InboundGateAPI. Called after grid spawned on target server.
        /// </summary>
        /// <param name="BiggestGrid"></param>
        /// <param name="AllGrids"></param>
        /// <param name="Gate"></param>
        /// <param name="gridSpawnPos"></param>
        /// <param name="targetServer"></param>
        /// <returns></returns>
        public virtual bool InboundGate(MyCubeGrid BiggestGrid, List<MyCubeGrid> AllGrids, GateAPI Gate, List<long> allPlayers, ref Vector3D gridSpawnPos, ref byte targetServer)
        {
            targetServer = 0;
            return true;
        }

        /// <summary>
        /// Outbound Gate Event API. Called on server where player is leaving
        /// </summary>
        /// <param name="grids"></param>
        /// <param name="fromGate"></param>
        public virtual void OutboundGate(IEnumerable<MyCubeGrid> grids, GateAPI fromGate)
        {

        }

        /// <summary>
        /// SpawnPad server side event. Called on the server where the spawn is originating from.
        /// </summary>
        /// <param name="spawnReqMsg"></param>
        /// <returns></returns>
        public virtual bool OutboundSpawnpad(ScriptSpawnMessage spawnReqMsg)
        {
            return true;
        }

        /// <summary>
        /// Scripted Button
        /// </summary>
        /// <param name="buttonPanel"></param>
        /// <param name="SteamID"></param>
        /// <param name="PlayerID"></param>
        public virtual void NexusButtonAction(MyButtonPanel buttonPanel, ulong SteamID, long PlayerID)
        {
           
            return;
        }


        /// <summary>
        /// BeforeSpawn method Inbound to this Server from Origin
        /// </summary>
        /// <param name="spawnReqMsg"></param>
        public virtual async Task InboundSpawnPad_Pre(ScriptSpawnMessage spawnReqMsg)
        {


            return;
        }

        /// <summary>
        /// AfterSpawn Completed method invoked Inbound to this Server from Origin.
        /// </summary>
        /// <param name="spawnedGrids"></param>
        public virtual async Task InboundSpawnPad_Post(HashSet<MyCubeGrid> spawnedGrids)
        {
            return;
        }


        /// <summary>
        /// Allow/Deny Grid Travel between instances (FlyingOnly). Returning false will push grids back OR deny jump drives. API users beware
        /// that other mods may use other means of transportation for moving grids. This just hooks into jumping and flying.
        /// </summary>
        /// <param name="fromSector"></param>
        /// <param name="toSector"></param>
        /// <returns></returns>
        public virtual bool CanGridsSwitchSector(SectorAPI fromSector, SectorAPI toSector, List<MyCubeGrid> grids, List<ulong> players)
        {
            return true;
        }


        /// <summary>
        /// Called when a player is about to jump to another sector. Returning false will deny the jump.
        /// </summary>
        /// <param name="fromSector"></param>
        /// <param name="toSector"></param>
        /// <param name="jumpTarget"></param>
        /// <param name="playerIDjumper"></param>
        /// <param name="mainGrid"></param>
        /// <returns></returns>
        public virtual (bool, string) CanGridsJumpSector(SectorAPI fromSector, SectorAPI toSector, Vector3D jumpTarget, long playerIDjumper, MyCubeGrid mainGrid)
        {
            return (true, "");
        }

        /// <summary>
        /// Called when a player joins the server
        /// </summary>
        /// <param name="steamID"></param>
        /// <param name="playername"></param>
        public virtual void OnPlayerJoin(ulong steamID, string playername)
        {

        }


        /// <summary>
        /// Called when a player leaves the server
        /// </summary>
        /// <param name="steamID"></param>
        /// <param name="playername"></param>
        public virtual void OnPlayerLeft(ulong steamID, string playername)
        {

        }








    }
}
