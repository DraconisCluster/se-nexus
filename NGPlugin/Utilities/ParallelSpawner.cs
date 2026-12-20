using NLog;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Entities;
using Sandbox.Game.GameSystems;
using Sandbox.Game.World.Generator;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game;
using VRage;
using VRageMath;
using VRage.Game.ModAPI.Ingame;
using Sandbox;
using System.Windows.Media;
using NGPlugin.BoundarySystem;

namespace NGPlugin.Utilities
{
    public class ParallelSpawner
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly int _maxCount;
        private readonly IEnumerable<MyObjectBuilder_CubeGrid> _grids;
        private readonly IEnumerable<PlayerItem> _players;
        private readonly Action<HashSet<MyCubeGrid>> _callback;
        private readonly HashSet<MyCubeGrid> _spawned;
        private MyObjectBuilder_CubeGrid _BiggestGrid;



        //Bounds
        private BoundingSphereD SphereD;
        private MyOrientedBoundingBoxD BoxD;
        private BoundingBoxD BoxAAB = new BoundingBoxD();

        //Delta
        private Vector3D Delta3D; //This should be a vector from the grids center, to that of the CENTER of the grid
        private Vector3D TargetPos = Vector3D.Zero;


        public ParallelSpawner(IEnumerable<MyObjectBuilder_CubeGrid> grids, IEnumerable<PlayerItem> players, Action<HashSet<MyCubeGrid>> callback = null)
        {
            _grids = grids;
            _maxCount = grids.Count();
            _callback = callback;
            _spawned = new HashSet<MyCubeGrid>();
            _players = players;
        }
        

        public async Task<bool> Start(Vector3D Target, bool LoadInOriginalPosition = true)
        {
            TargetPos = Target;
            if (_grids.Count() == 0)
            {
                //Simple grid/objectbuilder null check. If there are no gridys then why continue?
                return true;
            }


            // Fix for recent keen update. (if grids have projected grids saved then they will get the infinite streaming bug)
            
            
            foreach (var cubeGrid in _grids)
            {
                cubeGrid.PlayerPresenceTier = MyUpdateTiersPlayerPresence.Normal;
                cubeGrid.CreatePhysics = true;



                // Set biggest grid in grid group
                if (_BiggestGrid == null || _BiggestGrid.CubeBlocks.Count < cubeGrid.CubeBlocks.Count)
                    _BiggestGrid = cubeGrid;


            }


            Log.Info($"Starting grid spawning for {_BiggestGrid.DisplayName} Target: {Target}");


            //Remap to fix entity conflicts


            //This should return more than a bool (we only need to run on game thread to find a safe spot)

            var result = await AsyncInvoke.InvokeAsync<bool>(() => GameThreadSpawn(LoadInOriginalPosition));
            return result;
        }

        private bool GameThreadSpawn(bool LoadInOriginalPosition) 
        {
            if (CalculateSafePositionAndSpawn(LoadInOriginalPosition))
            {
               
                GameUtils.ClearAllCharactersBeforeSpawn(_players.ToList());

                foreach (var o in _grids)
                {
                    MyAPIGateway.Entities.CreateFromObjectBuilderParallel(o, false, Increment);
                }


                Log.Info($"Spawned {_BiggestGrid.DisplayName} @ {TargetPos}!", Brushes.SpringGreen);

                return true;
            }
            else
            {
                return false;
            }
        }



        private bool CalculateSafePositionAndSpawn(bool keepOriginalLocation)
        {
            try
            {

                //Calculate all required grid bounding objects
                FindGridBounds();



                //The center of the grid is not the actual center
                Delta3D = SphereD.Center - _BiggestGrid.PositionAndOrientation.Value.Position;


                //This has to be ran on the main game thread!
                if (keepOriginalLocation)
                {
                    //If the original spot is clear, return true and spawn
                    if (OriginalSpotClear())
                    {
                        return true;
                    }
                }


                //This is for aligning to gravity. If we are trying to find a safe spot, lets check gravity, and if we did recalculate, lets re-calc grid bounds
                if (CalculateGridPosition(TargetPos))
                {
                    //We only need to align to gravity if a new spawn position is required
                    EnableRequiredItemsOnLoad();

                    FindGridBounds();
                }


                //Find new spawn position either around character or last save (Target is specified on spawn call)
                var pos = FindPastePosition(TargetPos);
                if (!pos.HasValue)
                {
                    Log.Warn("No free spawning zone found! Stopping load!");
                    return false;
                }



                // Update grid position
                TargetPos = pos.Value;
                UpdateGridsPosition(TargetPos);


                return true;

            }
            catch (Exception Ex)
            {
                Log.Fatal(Ex);
                return false;
            }
        }

        private Vector3D? FindPastePosition(Vector3D Target)
        {
            MyGravityProviderSystem.CalculateNaturalGravityInPoint(Target, out float val);
            if (val == 0)
            {
                //following method is what SEworldgen uses. We only really need to use this in space
                return FindSuitableJumpLocationSpace(Target);
            }

            

            return MyEntities.FindFreePlaceCustom(Target, (float)SphereD.Radius, 90, 10, 1.5f, 10);
        }


        private Vector3D? FindSuitableJumpLocationSpace(Vector3D desiredLocation)
        {

            var mObjectsInRange = new List<MyObjectSeed>();
            var mEntitiesInRange = new List<MyEntity>();


            var inflated = SphereD;
            inflated.Radius *= 1.5;
            inflated.Center = desiredLocation;

            var vector3D = desiredLocation;

            MyProceduralWorldGenerator.Static.OverlapAllAsteroidSeedsInSphere(inflated, mObjectsInRange);
            var mObstaclesInRange = mObjectsInRange.Select(item3 => item3.BoundingVolume).ToList();
            mObjectsInRange.Clear();

            MyProceduralWorldGenerator.Static.GetAllInSphere<MyStationCellGenerator>(inflated, mObjectsInRange);
            mObstaclesInRange.AddRange(mObjectsInRange.Select(item4 => item4.UserData).OfType<MyFactionStation>().Select(myStation => new BoundingBoxD(myStation.Position - MyFactionStation.SAFEZONE_SIZE, myStation.Position + MyFactionStation.SAFEZONE_SIZE)).Where(item => item.Contains(vector3D) != 0));

            mObjectsInRange.Clear();


            MyGamePruningStructure.GetAllTopMostEntitiesInSphere(ref inflated, mEntitiesInRange);
            mObstaclesInRange.AddRange(from item5 in mEntitiesInRange where !(item5 is MyPlanet) select item5.PositionComp.WorldAABB.GetInflated(inflated.Radius));

            const int num = 10;
            var num2 = 0;
            BoundingBoxD? boundingBoxD = null;
            var flag2 = false;
            while (num2 < num)
            {
                num2++;
                var flag = false;
                foreach (var item6 in mObstaclesInRange
                             .Select(item6 => new { item6, containmentType = item6.Contains(vector3D) })
                             .Where(@t =>
                                 @t.containmentType == ContainmentType.Contains ||
                                 @t.containmentType == ContainmentType.Intersects)
                             .Select(@t => @t.item6))
                {
                    boundingBoxD ??= item6;
                    boundingBoxD = boundingBoxD.Value.Include(item6);
                    boundingBoxD = boundingBoxD.Value.Inflate(1.0);
                    vector3D = ClosestPointOnBounds(boundingBoxD.Value, vector3D);
                    flag = true;
                    break;
                }

                if (flag) continue;
                flag2 = true;
                break;
            }

            mObstaclesInRange.Clear();
            mEntitiesInRange.Clear();
            mObjectsInRange.Clear();
            if (flag2) return vector3D;
            return null;
        }
        private Vector3D ClosestPointOnBounds(BoundingBoxD b, Vector3D p)
        {
            Vector3D vector3D = (p - b.Center) / b.HalfExtents;
            switch (vector3D.AbsMaxComponent())
            {
                case 0:
                    if (vector3D.X > 0.0)
                    {
                        p.X = b.Max.X;
                    }
                    else
                    {
                        p.X = b.Min.X;
                    }
                    break;
                case 1:
                    if (vector3D.Y > 0.0)
                    {
                        p.Y = b.Max.Y;
                    }
                    else
                    {
                        p.Y = b.Min.Y;
                    }
                    break;
                case 2:
                    if (vector3D.Z > 0.0)
                    {
                        p.Z = b.Max.Z;
                    }
                    else
                    {
                        p.Z = b.Min.Z;
                    }
                    break;
            }
            return p;
        }


        private void FindGridBounds()
        {
            BoxAAB = new BoundingBoxD();


            MatrixD BiggestGridMatrix = _BiggestGrid.PositionAndOrientation.Value.GetMatrix();
            BoxAAB.Matrix.SetFrom(BiggestGridMatrix);

            Vector3D[] corners = new Vector3D[8];
            foreach (var grid in _grids)
            {
                BoundingBoxD box = grid.CalculateBoundingBox();
                box.Matrix.SetFrom(grid.PositionAndOrientation.Value.GetMatrix());
                BoxAAB.Include(ref box);
            }

            BoundingSphereD Sphere = BoundingSphereD.CreateFromBoundingBox(BoxAAB);
            BoxD = new MyOrientedBoundingBoxD(BoxAAB, BiggestGridMatrix);
            SphereD = new BoundingSphereD(BoxD.Center, Sphere.Radius);



            //Test bounds to make sure they are in the right spot



        }

        private bool OriginalSpotClear()
        {
            List<MyEntity> entities = new List<MyEntity>();
            MyGamePruningStructure.GetAllEntitiesInOBB(ref BoxD, entities);

            bool SpotCleared = true;
            foreach (var entity in entities.OfType<MyCubeGrid>())
            {

                MyOrientedBoundingBoxD OBB = new MyOrientedBoundingBoxD(entity.PositionComp.LocalAABB, entity.WorldMatrix);

                ContainmentType Type = BoxD.Contains(ref OBB);


                if (Type == ContainmentType.Contains || Type == ContainmentType.Intersects)
                {
                    SpotCleared = false;
                    break;
                }

            }

            return SpotCleared;
        }



        private void UpdateGridsPosition(Vector3D TargetPos)
        {

            //Translated point
            TargetPos -= Delta3D;


            //Now need to create a delta change from the initial position to the target position
            Vector3D Delta = TargetPos - _BiggestGrid.PositionAndOrientation.Value.Position;
            ParallelTasks.Parallel.ForEach(_grids, grid =>
            {
                Vector3D CurrentPos = grid.PositionAndOrientation.Value.Position;
                grid.PositionAndOrientation = new MyPositionAndOrientation(CurrentPos + Delta, grid.PositionAndOrientation.Value.Orientation.Forward, grid.PositionAndOrientation.Value.Orientation.Up);

            });
        }

        public void Increment(IMyEntity entity)
        {
            var grid = (MyCubeGrid)entity;
            _spawned.Add(grid);

            if (_spawned.Count < _maxCount)
                return;

            try
            {

                foreach (MyCubeGrid g in _spawned)
                {
                    MyAPIGateway.Entities.AddEntity(g, true);
                }

            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "Grid loading crashed!");
                return;
            }

            Log.Info($"Spawning Completed for {_BiggestGrid.DisplayName} @ {grid.PositionComp.GetPosition().ToString("0.0")}", Brushes.SpringGreen);
            _callback?.Invoke(_spawned);

        }





        /*  Align to gravity code.
         * 
         * 
         */

        private void EnableRequiredItemsOnLoad()
        {
            //This really doesnt need to be ran on the game thread since we are still altering the grid before spawn

            ParallelTasks.Parallel.ForEach(_grids, grid =>
            {

                grid.LinearVelocity = new SerializableVector3();
                grid.AngularVelocity = new SerializableVector3();

                int counter = 0;
                foreach (MyObjectBuilder_Thrust Block in grid.CubeBlocks.OfType<MyObjectBuilder_Thrust>())
                {
                    counter++;
                    Block.Enabled = true;
                }

                foreach (MyObjectBuilder_Reactor Block in grid.CubeBlocks.OfType<MyObjectBuilder_Reactor>())
                {
                    Block.Enabled = true;
                }

                foreach (MyObjectBuilder_BatteryBlock Block in grid.CubeBlocks.OfType<MyObjectBuilder_BatteryBlock>())
                {
                    Block.Enabled = true;
                    Block.SemiautoEnabled = true;
                    Block.ProducerEnabled = true;
                    Block.ChargeMode = 0;
                }

                grid.DampenersEnabled = true;
            });

        }

        private bool CalculateGridPosition(Vector3D Target)
        {
            Vector3D forwardVector = Vector3D.Zero;



            //Attempt to get gravity/Artificial gravity to align the grids to


            //Here you can adjust the offset from the surface and rotation.
            //Unfortunatley we move the grid again after this to find a free space around the character. Perhaps later i can incorporate that into
            //LordTylus's existing grid checkplament method
            float gravityRotation = 0f;

            Vector3 gravityDirectionalVector = MyGravityProviderSystem.CalculateNaturalGravityInPoint(Target);

            bool AllowAlignToNatrualGravity = false;
            if (AllowAlignToNatrualGravity && gravityDirectionalVector == Vector3.Zero)
            {
                gravityDirectionalVector = MyGravityProviderSystem.CalculateArtificialGravityInPoint(Target);
            }


            if (gravityDirectionalVector == Vector3.Zero)
                return false;


            //Calculate and apply grid rotation
            Vector3D upDirectionalVector;
            if (gravityDirectionalVector != Vector3.Zero)
            {

                gravityDirectionalVector.Normalize();
                upDirectionalVector = -gravityDirectionalVector;

                if (forwardVector == Vector3D.Zero)
                {
                    forwardVector = Vector3D.CalculatePerpendicularVector(gravityDirectionalVector);
                    if (gravityRotation != 0f)
                    {
                        MatrixD matrixa = MatrixD.CreateFromAxisAngle(upDirectionalVector, gravityRotation);
                        forwardVector = Vector3D.Transform(forwardVector, matrixa);
                    }
                }
            }
            else if (forwardVector == Vector3D.Zero)
            {
                forwardVector = Vector3D.Right;
                upDirectionalVector = Vector3D.Up;
            }
            else
            {
                upDirectionalVector = Vector3D.CalculatePerpendicularVector(-forwardVector);
            }

            BeginAlignToGravity(Target, forwardVector, upDirectionalVector);
            return true;

        }

        private void BeginAlignToGravity(Vector3D Target, Vector3D forwardVector, Vector3D upVector)
        {
            //Create WorldMatrix
            MatrixD worldMatrix = MatrixD.CreateWorld(Target, forwardVector, upVector);

            int num = 0;
            MatrixD referenceMatrix = MatrixD.Identity;
            MatrixD rotationMatrix = MatrixD.Identity;

            //Find biggest grid and get their postion matrix
            ParallelTasks.Parallel.ForEach(_grids, grid =>
            {
                //Option to clone the BP
                if (grid.CubeBlocks.Count > num)
                {
                    num = grid.CubeBlocks.Count;
                    referenceMatrix = grid.PositionAndOrientation.Value.GetMatrix();
                    rotationMatrix = FindRotationMatrix(grid);
                }
            });

            //Huh? (Keen does this so i guess i will too) My guess so it can create large entities
            MyEntities.IgnoreMemoryLimits = true;

            //Update each grid in the array
            ParallelTasks.Parallel.ForEach(_grids, grid =>
            {
                if (grid.PositionAndOrientation.HasValue)
                {
                    MatrixD matrix3 = grid.PositionAndOrientation.Value.GetMatrix() * MatrixD.Invert(referenceMatrix) * rotationMatrix;
                    grid.PositionAndOrientation = new MyPositionAndOrientation(matrix3 * worldMatrix);
                }
                else
                {
                    grid.PositionAndOrientation = new MyPositionAndOrientation(worldMatrix);
                }
            });
        }

        public static MatrixD FindRotationMatrix(MyObjectBuilder_CubeGrid cubeGrid)
        {


            var resultMatrix = MatrixD.Identity;
            var cockpits = cubeGrid.CubeBlocks.OfType<MyObjectBuilder_Cockpit>()
                .Where(blk =>
                {
                    return !(blk is MyObjectBuilder_CryoChamber)
                        && blk.SubtypeName.IndexOf("bathroom", StringComparison.InvariantCultureIgnoreCase) == -1;
                })
                .ToList();

            MyObjectBuilder_CubeBlock referenceBlock = cockpits.Find(blk => blk.IsMainCockpit) ?? cockpits.FirstOrDefault();




            if (referenceBlock == null)
            {
                var remoteControls = cubeGrid.CubeBlocks.OfType<MyObjectBuilder_RemoteControl>().ToList();
                referenceBlock = remoteControls.Find(blk => blk.IsMainCockpit) ?? remoteControls.FirstOrDefault();


            }

            if (referenceBlock == null)
            {
                referenceBlock = cubeGrid.CubeBlocks.OfType<MyObjectBuilder_LandingGear>().FirstOrDefault();
            }





            if (referenceBlock != null)
            {
                if (referenceBlock.BlockOrientation.Up == Base6Directions.Direction.Right)
                    resultMatrix *= MatrixD.CreateFromAxisAngle(Vector3D.Forward, MathHelper.ToRadians(-90));
                else if (referenceBlock.BlockOrientation.Up == Base6Directions.Direction.Left)
                    resultMatrix *= MatrixD.CreateFromAxisAngle(Vector3D.Forward, MathHelper.ToRadians(90));
                else if (referenceBlock.BlockOrientation.Up == Base6Directions.Direction.Down)
                    resultMatrix *= MatrixD.CreateFromAxisAngle(Vector3D.Forward, MathHelper.ToRadians(180));
                else if (referenceBlock.BlockOrientation.Up == Base6Directions.Direction.Forward)
                    resultMatrix *= MatrixD.CreateFromAxisAngle(Vector3D.Left, MathHelper.ToRadians(-90));
                else if (referenceBlock.BlockOrientation.Up == Base6Directions.Direction.Backward)
                    resultMatrix *= MatrixD.CreateFromAxisAngle(Vector3D.Left, MathHelper.ToRadians(90));
            }



            return resultMatrix;
        }

    }
}
