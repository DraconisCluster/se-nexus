using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Media;
using VRage.Groups;
using VRageMath;

namespace NGPlugin.Utilities
{
    public static class Extensions
    {
        public static bool TryGetIdentity(this MyPlayerCollection players, ulong steamID, out MyIdentity identity)
        {
            identity = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(steamID));
            if (identity == null)
                return false;

            return true;

        }

        public static bool TryGetIdentity(this MyPlayerCollection players, long identityID, out MyIdentity identity)
        {
            identity = MySession.Static.Players.TryGetIdentity(identityID);
            if (identity == null)
                return false;

            return true;

        }
    }

    public static class GridExtensions
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static void OrganizeGridCollection(this MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group GridGroup, out List<MyCubeGrid> AllGrids, out MyCubeGrid BiggestGrid)
        {
            AllGrids = new List<MyCubeGrid>();
            BiggestGrid = null;

            int BlocksCount = 0;
            foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node groupNodes in GridGroup.Nodes)
            {

                MyCubeGrid grid = groupNodes.NodeData;

                if (grid.Physics == null)
                    continue;

                if (grid.BlocksCount > BlocksCount)
                {
                    BlocksCount = grid.BlocksCount;
                    BiggestGrid = grid;
                }

                AllGrids.Add(grid);
            }
        }

        public static List<ulong> getSteamIdsInGrids(this IEnumerable<MyCubeGrid> Grids)
        {
            List<ulong> Players = new List<ulong>();
            foreach (MyCubeGrid grid in Grids)
            {
                foreach (var Block in grid.GetFatBlocks<MyCockpit>())
                {
                    if (Block?.Pilot != null)
                    {
                        //Found legit Pilot!
                        MyCharacter Character = Block.Pilot;
                        Players.Add(Character.ControlSteamId);
                    }
                }
            }

            return Players;
        }

        

        public static MyOrientedBoundingBoxD getGridsOBB(this IEnumerable<MyCubeGrid> grids)
        {
            MyCubeGrid biggestgrid = grids.getBiggestGrid();

            BoundingBox myAABB = biggestgrid.PositionComp.LocalAABB;
            MatrixD worldMatrix = biggestgrid.WorldMatrix;
            MatrixD orientatedMarix = biggestgrid.PositionComp.WorldMatrixNormalizedInv;

            foreach(var grid in grids)
            {
                if (grid == biggestgrid)
                    continue;

                Quaternion localQuat = Quaternion.CreateFromRotationMatrix(grid.WorldMatrix);
                MyOrientedBoundingBox localOBB = new MyOrientedBoundingBox(grid.PositionComp.WorldAABB.Center, grid.PositionComp.LocalAABB.HalfExtents, localQuat);
                localOBB.Transform(orientatedMarix);
                myAABB.Include(localOBB.GetAABB());
            }

            return new MyOrientedBoundingBoxD(myAABB, worldMatrix);

        }

        public static MyCubeGrid getBiggestGrid(this IEnumerable<MyCubeGrid> grids)
        {
            return grids.Aggregate((i1, i2) => i1.BlocksCount > i2.BlocksCount ? i1 : i2);
        }


        public static void CloseAllGrids(this IEnumerable<MyCubeGrid> Grids, string reason = null)
        {
            StringBuilder Builder = new StringBuilder();


            


            Builder.Append("Closing the following grids: ");

            foreach (var grid in Grids)
            {
                if (grid is null)
                    continue;

                Builder.Append(grid.DisplayName + ", ");
                grid.Close();
            }

            


            if (reason != null)
            {
                Builder.Append("Reason: " + reason);
            }

            Log.Info(Builder.ToString(), Brushes.Coral);
        }

    }
}
