using Sandbox.Definitions;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using VRage.Utils;
using VRageMath;
using Sandbox.Game.World;
using NGPlugin.BoundarySystem;
using NGPlugin.BoundarySystem.Sectors;
using NLog;
using NexusAPI.Utilities;
using NexusAPI.Attributes;
using SpaceEngineers.Game.SessionComponents;

namespace NGPlugin.SyncComponents.Gameplay
{
    public class GlobalEncounters : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public override bool ShouldRun()
        {
            return RegionHandler.isSectored;
        }
       




        [PatchPrefix]
        [PatchAttribute(typeof(MyGlobalEncountersGenerator), "GetSpawnPositionNearPlanet")]
        private static bool GetSpawnPositionNearPlanet(ref bool __result, MySpawnGroupDefinition spawnGroup, ref Vector3D spawnPosition)
        {

            // Attempt to get target planet from name
            string SpawnGroupName = spawnGroup?.Id.SubtypeName ?? spawnGroup.DisplayNameText ?? "Unknown";
            spawnPosition = Vector3D.Zero;
            List<MyPlanet> myPlanets = new List<MyPlanet>();
            __result = false;

            foreach (MyPlanet ent in MyPlanets.GetPlanets())
            {
                SphereSector PlanetVolume = new SphereSector(ent.PositionComp.WorldAABB.Center, ent.MaximumRadius);
                if (RegionHandler.TryGetSmallestSector(PlanetVolume, out TreeNode<SectorAPI> smallestSector) && smallestSector.Data.OnServerID == RegionHandler.ThisServer.ServerID)
                    myPlanets.Add(ent);
            }

            spawnPosition = Vector3D.Zero;
            if (myPlanets.Count == 0)
            {
                Log.Error("Can't spawn global encounter. There is no planet - + " + SpawnGroupName);
                return false;
            }

            MyPlanet randomItemFromList = myPlanets.GetRandomItemFromList();
            MyGravityProviderComponent myGravityProviderComponent = randomItemFromList.Components.Get<MyGravityProviderComponent>();
            float num = randomItemFromList.MaximumRadius;
            if (myGravityProviderComponent != null)
            {
                num = myGravityProviderComponent.GravityLimit;
            }
            int num2 = Math.Max(0, spawnGroup.GlobalEncounterSettings.MinPlanetProximityDistance);
            int num3 = Math.Max(0, spawnGroup.GlobalEncounterSettings.MaxPlanetProximityDistance);
            if (num2 > num3)
            {
                Log.Error("Can't spawn global encounter. Max distance is smaller than min distance - + " + SpawnGroupName);
                return false;
            }
            int randomInt = MyUtils.GetRandomInt(num2, num3);
            num += (float)randomInt;
            num += spawnGroup.SpawnRadius;

            //This is search area
            BoundingSphereD sphere = new BoundingSphereD(randomItemFromList.PositionComp.GetPosition(), num);
            Vector3D? vector3D = GetValidSpawnPosition(spawnGroup, sphere, spawnGroup.SpawnRadius);

            if (!vector3D.HasValue)
            {
                Log.Error("Place to spawn global encounter not found - + " + SpawnGroupName);
                return false;
            }

            Log.Info($"Spawning global encounter {SpawnGroupName} @ {vector3D.Value}", System.Windows.Media.Brushes.SpringGreen);
            spawnPosition = vector3D.Value;
            __result = true;
            return false;
        }



        [PatchPrefix]
        [PatchAttribute(typeof(MyGlobalEncountersGenerator), "GetSpawnPositionInSpace")]

        private static bool GetSpawnPositionInSpace(ref bool __result, MySpawnGroupDefinition spawnGroup, ref Vector3D spawnPosition)
        {
            //Weird distance checks thing
            string SpawnGroupName = spawnGroup?.Id.SubtypeName ?? spawnGroup.DisplayNameText ?? "Unknown";
            int num = Math.Max(0, spawnGroup.GlobalEncounterSettings.MinDistanceFromCenter);
            int num2 = Math.Max(0, spawnGroup.GlobalEncounterSettings.MaxDistanceFromCenter);
            float num3 = Math.Min(MySession.WorldSafeHalfExtent(), num2);
            float num4 = (MySession.IsWorldLimited() ? num3 : ((float)num2));
            float num5 = num4 - (float)num;
            __result = false;

            if (num5 < 0f)
            {
                Log.Error("Can't spawn global encounter. Min distance is smaller than max distance of the world - + " + SpawnGroupName);
                return false;
            }

            float spawnRadius = spawnGroup.SpawnRadius;
            if (spawnRadius > num5)
            {
                Log.Error("Can't spawn global encounter. It's bigger than distance between min and max - + " + SpawnGroupName);
                return false;
            }



            /* Get possible spawn position */
            List<SectorAPI> ServerChildSectors = RegionHandler.ThisServer.ChildSectors;

            if(ServerChildSectors.Count == 0)
            {
                Log.Error("No Valid Spawn Positions on this server!");
                return false;
            }

            ServerChildSectors.ShuffleList(); //Randomize list if possible
            spawnPosition = Vector3D.Zero;

            

            SectorAPI TargetSpawnSector = ServerChildSectors.First();
            if (TargetSpawnSector == null)
            {
                Log.Error("Can't spawn global encounter. There is no sector - + " + SpawnGroupName);
                return false;
            }

            //This is search area
            BoundingSphereD sphere = TargetSpawnSector.GetMaxBoundingSphereInside();

            Vector3D? vector3D = GetValidSpawnPosition(spawnGroup, sphere, spawnRadius);

           

            if (!vector3D.HasValue)
            {
                Log.Error("Place to spawn global encounter not found - + " + SpawnGroupName);
                return false;
            }

            Log.Info($"Spawning global encounter {SpawnGroupName} @ {vector3D.Value}", System.Windows.Media.Brushes.SpringGreen);
            spawnPosition = vector3D.Value;
            __result = true;
            return false;
        }
        public static Vector3D? GetValidSpawnPosition(MySpawnGroupDefinition spawnGroup, BoundingSphereD sphere, float SpawnCheckRadius)
        {
            double Tolerance = 20;
            double MaxRadius = Math.Max(sphere.Radius, spawnGroup.GlobalEncounterSettings.MaxDistanceFromCenter) - SpawnCheckRadius - Tolerance;
            double MinRadius = SpawnCheckRadius + Tolerance;

           

            Vector3D? targetPos = Vector3D.Zero;
            for (int i = 0; i < 30; i++)
            {

                Vector3D center = sphere.Center;
                float TargetSpawnRadius = (float)MyUtils.GetRandomDouble(MinRadius, MaxRadius);
                Vector3 vector = MyUtils.GetRandomVector3Normalized();



                Vector3D newPosition = center + (vector * TargetSpawnRadius);

               

                targetPos = MyEntities.TestPlaceInSpace(newPosition, SpawnCheckRadius);
                if (!targetPos.HasValue)
                    continue;

                if (RegionHandler.TryGetSmallestSector(targetPos.Value, out var SmallestSector))
                {
                    if (SmallestSector.Data.OnServerID == RegionHandler.ThisServer.ServerID)
                    {
                        break;
                    }
                }


   
            }

            return targetPos;
        }





    }
}
