using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Structures;
using NLog;
using Sandbox.Game.World;
using System.Collections.Generic;
using VRageMath;
using NGPlugin.SyncComponents.Players;

namespace NGPlugin.SyncComponents.Servers
{
    public class InfoProviderComponent : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static Dictionary<ulong, QuestLog> SectorProviderDictionary = new Dictionary<ulong, QuestLog>();
        private List<ulong> pendingRemoves = new List<ulong>();

        public override void Initialize()
        {
            PlayerEvents.joinCompleted += PlayerEvents_joinCompleted;
            PlayerEvents.playerLeft += PlayerEvents_playerLeft;
            base.Initialize();
        }

        private void PlayerEvents_playerLeft(object sender, MyPlayer e)
        {
            SectorProviderDictionary.Remove(e.Id.SteamId);
        }

        private void PlayerEvents_joinCompleted(object sender, ulong e)
        {
            /* Remove any existing  */
            SectorProviderDictionary.Remove(e);


            

            QuestLog log = new QuestLog(e);
            if (!log.TryShowMotd())
                return;

            /* Add new */
            SectorProviderDictionary.Add(e, log);
        }

        public override void Update60()
        {

            if (SectorProviderDictionary.Count == 0 && pendingRemoves.Count == 0)
                return;

            
            foreach(var kvp in SectorProviderDictionary)
            {
                if (!kvp.Value.update())
                {
                    pendingRemoves.Add(kvp.Key);
                }
            }

            foreach (var item in pendingRemoves)
            {
                SectorProviderDictionary.Remove(item);
            }

            pendingRemoves.Clear();
            base.Update60();
        }



        public static void ProvideSectorInfo(Vector3D position, ulong steamID)
        {
            SectorProviderDictionary.Remove(steamID);

            if(!RegionHandler.TryGetSmallestSector(position, out TreeNode<SectorAPI> SmallestNode))
                return;

            SectorAPI sector = SmallestNode.Data;

            QuestLog log = new QuestLog(steamID, sector);
            SectorProviderDictionary.Add(steamID, log);

        }

        public static QuestLog ProvideSectorInfo(ulong steamID, string title, string[] details )
        {
            return null;

            //return log;
        }







    }
}
