using NexusAPI.Networking;
using NGPlugin.BoundarySystem;
using NGPlugin.Utilities;
using ProtoBuf;
using Sandbox.Game.Entities;
using SpaceEngineers.Game.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VRage.Game;
using static SpaceEngineers.Game.World.MySpaceRespawnComponent;
using NGPlugin.SyncComponents.Players;

namespace NGPlugin.Messages
{
    [ProtoContract]
    public class RespawnRequestMessage : MessageBase
    {
        [ProtoMember(1)]
        public long IdentityID;

        [ProtoMember(2)]
        public ulong SteamID;

        [ProtoMember(3)]
        public bool includePublicSpawns;

        //Requesting true, not: sending respawns
        [ProtoMember(4)]
        public bool Requesting;

        [ProtoMember(5)]
        public bool Spawning;

        [ProtoMember(6)]
        public long SpawnPoint;

        [ProtoMember(7, IsRequired = true)]
        public List<RespawnPointInfo> RespawnLocations = new List<RespawnPointInfo>();

        [ProtoMember(8, IsRequired = true)]
        public List<GridBuilder> GridBuilder = new List<GridBuilder>();

        [ProtoMember(9, IsRequired = true)]
        public List<RespawnPointInfo> ReceivedSpawns = new List<RespawnPointInfo>();


        public void GetRespanws(RespawnRequestMessage Message)
        {
            RespawnSync.ignoreRespawns = true;
            Task<List<RespawnPointInfo>> ScannedPoints = AsyncInvoke.InvokeAsync<RespawnRequestMessage, List<RespawnPointInfo>>(GetSpawnsForPlayer, Message);
            ScannedPoints.Wait(3000);
            RespawnSync.ignoreRespawns = false;

            //Get Grids
            List<long> Grids = new List<long>();
            List<GridBuilder> TotalBuilders = new List<GridBuilder>();


            foreach (var Item in ScannedPoints.Result)
            {

                if (Grids.Contains(Item.MedicalRoomGridId))
                {
                    continue;
                }
                else
                {
                    Grids.Add(Item.MedicalRoomGridId);
                }
            }

            //Get Grids ObjectBuilders
            foreach (long Grid in Grids)
            {

                List<MyCubeGrid> AllGrids = GameUtils.FindGrids(Grid);
                GridBuilder Builder = new GridBuilder();
                foreach (MyCubeGrid grid in AllGrids)
                {
                    if (!(grid.GetObjectBuilder() is MyObjectBuilder_CubeGrid objectBuilder))
                        throw new ArgumentException(grid + " has a ObjectBuilder thats not for a CubeGrid");

                    Builder.New = true;
                    Builder.AddGrid(objectBuilder);
                }

                //Wipe any projections for speeding up
                GameUtils.WipeProjectors(Builder.Grids, true, true);
                TotalBuilders.Add(Builder);
            }

         

            RespawnLocations = ScannedPoints.Result;
            GridBuilder = TotalBuilders;
            return;
        }

        private static List<RespawnPointInfo> GetSpawnsForPlayer(RespawnRequestMessage Message)
        {
            ClearToken<MyRespawnPointInfo> SpawnPoints = MySpaceRespawnComponent.GetAvailableRespawnPoints(Message.IdentityID, true);
            List<RespawnPointInfo> ScannedPoints = GetSerializableSpawnPoints(SpawnPoints.List, Message.ReceivedSpawns);
            ((IDisposable)SpawnPoints).Dispose();
            return ScannedPoints;
        }


        private static List<RespawnPointInfo> GetSerializableSpawnPoints(List<MyRespawnPointInfo> SpawnPoints, List<RespawnPointInfo> ExistingSpawns)
        {
            // Build HashSet for O(1) lookups instead of O(n) with .Any()
            HashSet<long> existingSpawnIds = new HashSet<long>(ExistingSpawns.Select(x => x.MedicalRoomId));

            // Pre-calculate server abbreviation prefix once
            string serverPrefix = Main.Config.EnableServerAbbreviations && !string.IsNullOrEmpty(RegionHandler.ThisServer.ServerAbbreviation)
                ? $"[{RegionHandler.ThisServer.ServerAbbreviation}] "
                : string.Empty;

            // Pre-allocate list with estimated capacity
            List<RespawnPointInfo> SerializableList = new List<RespawnPointInfo>(SpawnPoints.Count);

            foreach (MyRespawnPointInfo Info in SpawnPoints)
            {
                // Skip if already exists (O(1) HashSet lookup)
                if (existingSpawnIds.Contains(Info.MedicalRoomId))
                    continue;

                string medicalRoomName = string.IsNullOrEmpty(serverPrefix) 
                    ? Info.MedicalRoomName 
                    : serverPrefix + Info.MedicalRoomName;

                SerializableList.Add(new RespawnPointInfo(Info, medicalRoomName, false, Main.Config.ServerID));
            }

            return SerializableList;
        }

    }

}
