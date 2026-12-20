using NexusAPI.ConfigAPI;
using NexusAPI.Messages;
using Sandbox.Game.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VRageMath;

namespace NexusScriptAPI
{
    public class NexusScript
    {
        /* Script interface contains all possible methods for scripts */

        [ScriptTypeAttribute(ScriptType.TransferScript)]
        public virtual void StartTransfer(string name, string foo, string bar) { }

        /* Discord Script */
        [ScriptTypeAttribute(ScriptType.DLinkScript)]
        public virtual bool discordLink(ulong steamID, ulong discordID)
        {
            return true;
        }

        [ScriptTypeAttribute(ScriptType.OutboundSpawnScript)]
        public virtual bool OutboundSpawnpad(ScriptedSpawnMessage spawnReqMsg, dynamic playerList)
        {
            return true;
        }

        [ScriptTypeAttribute(ScriptType.InboundSpawnScript_Pre)]
        public virtual void InboundSpawnPad_Pre(object spawningGrids, object spawningPlayers, object spawnPos, bool alignToGravity, string customdata)
        {
            return;
        }

        [ScriptTypeAttribute(ScriptType.InboundSpawnScript_Post)]
        public virtual void InboundSpawnPad_Post(object spawnedGrids)
        {
            return;
        }



        [ScriptTypeAttribute(ScriptType.GateScript)]
        public virtual bool InboundGate(ref MyCubeGrid BiggestGrid, ref List<MyCubeGrid> AllGrids, ref GateAPI Gate, ref Vector3D spawnPos, ref byte targetServer)
        {
            targetServer = 0;
            return true;
        }


        [ScriptTypeAttribute(ScriptType.GateScript)]
        public virtual void OutboundGate(ref IEnumerable<MyCubeGrid> grids, ref GateAPI fromGate)
        {

        }

    }
}
