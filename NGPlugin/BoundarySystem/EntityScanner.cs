using Sandbox.Game.World;
using Sandbox;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Sandbox.Game.Entities;
using NGPlugin.Utilities;
using VRageMath;
using VRage.Game.Components;
using Sandbox.Game.Entities.Character;
using VRage.Game.Entity;
using Sandbox.Game.Multiplayer;
using Torch.Mod.Messages;
using NGPlugin.Config;
using NGPlugin.BoundarySystem.Sectors;
using NexusAPI.Utilities;
using NGPlugin.Scripts;
using Torch.Managers.PatchManager;
using Torch.Server;
using System.Reflection;
using HarmonyLib;
using Sandbox.ModAPI;
using System.Windows.Media;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.BoundarySystem
{
    public class EntityScanner : SyncBase
    {
        private static Stopwatch S = new Stopwatch();
        private bool isScanReady = true;
        private const ushort scanWarningLimit = 60;
        private ushort previousScanCount = 0;
        public static readonly int HudTimerInterval = 1000;
        const string font = "White";

        private List<MyEntity> pushedEntities = new List<MyEntity>();
        private MethodInfo EnableDampeners;

        private int previousScannedGridCount = 0;
        private int DeletedGridsNotInCorrectSector = 0;
        private int DeletedCharactersNotInCorrectSector = 0;

        private readonly OnlineServerSync onlineSync;

        private readonly Configs config;
        private readonly TorchServer server;

        public EntityScanner(OnlineServerSync onlineSync, Configs config, TorchServer server)
        {
            this.onlineSync = onlineSync;
            this.config = config;
            this.server = server;
        }

        public override void Patch(PatchManager patcher)
        {

            EnableDampeners = AccessTools.Method(typeof(MyCubeGrid), "EnableDampingInternal");
            base.Patch(patcher);
        }



        public override void Update60()
        {
            if (!server.IsRunning || !MySession.Static.Ready || MySandboxGame.IsPaused)
                return;


            if (!ScanReady())
                return;

            S.Restart();

            /* Scan Huds */
            UpdatePlayerHuds();

            /* Scan Grids */
            ScanEntities();

            S.Stop();

            if (false && config.debugMode)
                log.Info($"Boundry Thread Elapsed: {S.ElapsedMilliseconds}ms");
        }

        public override void Update15()
        {

            if (pushedEntities.Count == 0)
                return;


            for (int i = pushedEntities.Count - 1; i >= 0; i--)
            {
                MyEntity ent = pushedEntities[i];


                //Remove the ent
                if (ent == null || ent.MarkedForClose || !ent.InScene || ent.Closed)
                {
                    pushedEntities.Remove(ent);
                    continue;
                }

                Vector3D pos = ent.PositionComp.GetPosition();

                //Grids are outside of my largest sector. Delete?

                SectorAPI TargetSector;
                if (!RegionHandler.TryGetSmallestSector(pos, out TreeNode<SectorAPI> SmallestNode))
                {
                    //Grid is outside of general space. Which shouldnt be possible
                    continue;
                }


                //Check to see if our moved entity is now inside a valid sector on this server
                TargetSector = SmallestNode.Data;
                if (TargetSector.OnServerID == config.ServerID)
                {
                    pushedEntities.Remove(ent);
                    continue;
                }


                Vector3 directionalVector = RegionHandler.GetNearestBorderDirection(pos, out _, out _);

                float velocity = ent.Physics.LinearVelocity.Length();
                float accel = ent.Physics.LinearAcceleration.Length();

                if (velocity <= 1)
                    velocity = 1;

                if (accel <= 1)
                    accel = 50;

                if (ent is MyCubeGrid grid)
                {
                    if (!grid.DampenersEnabled && grid.EntityThrustComponent != null)
                    {
                        ToggleDampeners(grid);
                    }

                    //Calculate force for grid
                    Vector3 force = directionalVector * velocity * ent.Physics.Mass * 20;
                    force += accel * ent.Physics.Mass * 20;



                    grid.Physics.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, force, grid.Physics.CenterOfMassWorld, Vector3.Zero);
                }else if(ent is MyCharacter character)
                {
                    //Calculate force for character
                    Vector3 force = directionalVector * velocity * ent.Physics.Mass * 50;
                    force += accel * ent.Physics.Mass * 4;
                    character.Physics.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, force, character.PositionComp.GetPosition(), Vector3.Zero);
                }


            }

            base.Update15();
        }

        public void ToggleDampeners(MyCubeGrid grid)
        {
            // Iterate through all entities in the game
            foreach (var block in grid.GetFatBlocks())
            {
                if (block is IMyShipController controller)
                {
                    if (controller.IsMainCockpit && !controller.DampenersOverride)
                    {
                        // This is the main ship controller (if defined)
                        controller.DampenersOverride = true;
                    }
                }
            }

            // If no main cockpit is set, fall back to the first ship controller found
            foreach (var block in grid.GetFatBlocks())
            {
                if (block is IMyShipController controller && !controller.DampenersOverride)
                {
                    // This is the main ship controller (if defined)
                    controller.DampenersOverride = true;
                }
            }



            return; // No controller found
        }






        private bool ScanReady()
        {
            if (isScanReady == false)
            {
                if (previousScanCount > scanWarningLimit)
                {
                    log.Warn($"Aborted Boundary Scans! The previous scan has yet to finish and the game isnt paused! Is this a SS issue? Previous Grid-Scan-Count: ");
                    previousScanCount = 0;
                    isScanReady = true;
                }
                else
                {
                    previousScanCount++;
                }
            }

            return isScanReady;
        }

        private void ScanEntities()
        {
            try
            {
                isScanReady = false;

                ScanGrids();
                ScanCharacters();

                if (config.WipeGridsInIncorrectSectorsOnStartup)
                {
                    config.WipeGridsInIncorrectSectorsOnStartup = false;
                    log.Info("Deleted " + DeletedGridsNotInCorrectSector + " grids that werent in the right sector!", Brushes.SpringGreen);
                    log.Info("Deleted " + DeletedCharactersNotInCorrectSector + " characters that werent in the right sector!", Brushes.SpringGreen);
                    log.Info("GridCloseMarking complete! Please wait a few minuets then stop the server and disable the config!", Brushes.SpringGreen);


                    DeletedGridsNotInCorrectSector = 0;
                }

            }
            catch (Exception ex)
            {
                log.Fatal(ex, "Boundary Thread Crashed!");
            }
            finally
            {
                isScanReady = true;
            }
        }

        private void ScanGrids()
        {
            previousScannedGridCount = MyCubeGridGroups.Static.Physical.Groups.Count;

            foreach (var group in MyCubeGridGroups.Static.Physical.Groups)
            {
                if (group.Nodes.Count == 0)
                    continue;


                group.OrganizeGridCollection(out List<MyCubeGrid> GridList, out MyCubeGrid BiggestGrid);
                if (BiggestGrid == null || !BiggestGrid.InScene || BiggestGrid.MarkedForClose || BiggestGrid.Closed)
                    continue;

                if (IgnoreStaticGridCheck(BiggestGrid))
                    continue;





                //Need to scan grids for sectors
                if (RegionHandler.isSectored)
                {
                    GridBoundaryScanned(BiggestGrid, GridList);
                }


                //Scan grids for gates
                GateSync.GridScanned(BiggestGrid, GridList);

            }
        }

        public void GridBoundaryScanned(MyCubeGrid BiggestGrid, List<MyCubeGrid> AllGrids)
        {
            Vector3D Pos = BiggestGrid.PositionComp.WorldAABB.Center;




            //Gets the smallest sector the position is in (Inside the bubble)
            SectorAPI TargetSector;
            if (!RegionHandler.TryGetSmallestSector(Pos, out TreeNode<SectorAPI> SmallestNode))
            {
                log.Warn($"Grid {BiggestGrid.DisplayName} is outside of the largest sector!");
                return;
            }

            TargetSector = SmallestNode.Data;


            //Gets the nearest sector. This is by checking the radius
            SectorAPI CurrentSector = RegionHandler.GetNearestSector(Pos);
            if (TargetSector.OnServerID != config.ServerID)
            {
                if (config.WipeGridsInIncorrectSectorsOnStartup)
                {
                    AllGrids.CloseAllGrids("Grid was not in the correct sector! Removing!");
                    DeletedGridsNotInCorrectSector++;
                    return;
                }

                if (config.AllowInboundNPCs == false && BiggestGrid.AreOwnersNPCs())
                {
                   AllGrids.CloseAllGrids("Not allowed OutBound NPC Grids!");
                   return;
                }


                List<ulong> Players = AllGrids.getSteamIdsInGrids();

                /* Boundary Script Check */
                bool scriptCheck = true;
                if(ScriptCompiler.TryGetScript(CurrentSector.SectorBoundaryScript, out CompiledScriptAPI script))
                {
                    scriptCheck = script.CompiledObject.CanGridsSwitchSector(CurrentSector, TargetSector, AllGrids, Players);
                }

                if (onlineSync.TryJoin(TargetSector.OnServerID, Players, out OnlineServerSync.FailedJoinMessage Reason) && scriptCheck)
                {
                    TransportSync.RequestGridTransfer(AllGrids, BiggestGrid, TargetSector.ParentServer, Pos);
                }
                else
                {
                    if (!pushedEntities.Contains(BiggestGrid) && BiggestGrid.Physics != null)
                        pushedEntities.Add(BiggestGrid);
                }


            }
            else if (TargetSector.OnServerID == CurrentSector.OnServerID && !TargetSector.Equals(CurrentSector))
            {
                //We need to invoke SectorInfoProvider!

            }

        } 

        private void ScanCharacters()
        {
            foreach (MyCharacter Character in MyEntities.GetEntities().OfType<MyCharacter>())
            {
                if (!Character.InScene || Character.IsSitting || Character.MarkedForClose || Character.IsDead || Character.IsBot || Character.IsOnLadder || string.IsNullOrEmpty(Character.DisplayName) || !Character.GetPlayerId(out var ID) || ID.SteamId == 0)
                    continue;

                if (RegionHandler.isSectored)
                    onCharacterScanned(Character);
            }
        }

        private void onCharacterScanned(MyCharacter character)
        {
            Vector3D Pos = character.PositionComp.GetPosition();





            SectorAPI TargetSector;
            if (!RegionHandler.TryGetSmallestSector(Pos, out TreeNode<SectorAPI> SmallestNode))
            {
                log.Warn("Character outside of range!");
                EntityOutsideOfRange(character);
                return;
            }

            TargetSector = SmallestNode.Data;

            SectorAPI CurrentSector = RegionHandler.GetNearestSector(Pos);
            if (TargetSector.OnServerID == config.ServerID)
                return;

            //Wipe characters on startup
            if (config.WipeGridsInIncorrectSectorsOnStartup)
            {
                character.Close();
                DeletedCharactersNotInCorrectSector++;
                return;
            }


            //check to see if the character is near a grid so it doesnt get transfered before a grid
            BoundingSphereD sphere = new BoundingSphereD(Pos, 50);
            List<MyEntity> Entities = new List<MyEntity>();

            MyGamePruningStructure.GetAllEntitiesInSphere(ref sphere, Entities);
            if (Entities.OfType<MyCubeGrid>().Count() > 0)
                return;

            if (onlineSync.TryJoin(TargetSector.OnServerID, new List<ulong>() { character.ControlSteamId }, out OnlineServerSync.FailedJoinMessage msg))
            {


                TransportSync.RequestCharacterTransfer(character, TargetSector.ParentServer);
            }
            else
            {
                //Push character back into their sector
                if (!pushedEntities.Contains(character) && character.Physics != null)
                    pushedEntities.Add(character);
            }

        }


        private static Dictionary<ulong, DrawDebug> keyValuePairs = new Dictionary<ulong, DrawDebug>();

        private void UpdatePlayerHuds()
        {

            foreach (MyPlayer Player in MySession.Static.Players.GetOnlinePlayers())
            {



                if (Player.Character == null || Player.Character.IsDead || Player.Character.MarkedForClose || Player.IsBot || Player.Id.SteamId == 0L || string.IsNullOrEmpty(Player.DisplayName) || Player.Id.SteamId == Sync.MyId || Player.Controller.ControlledEntity == null)
                    continue;




                if (RegionHandler.isSectored)
                    TransportSync.displayHud(Player);
                //Loop through all online players
            }
        }

        private void EntityOutsideOfRange(MyEntity entity)
        {
            Vector3D Pos = entity.PositionComp.GetPosition();
            SectorAPI CurrentSector = RegionHandler.GetNearestSector(Pos);

            log.Error($"Entity outside! [{CurrentSector.SectorID}] - {CurrentSector.SectorBoundaryScript}");
            if (string.IsNullOrEmpty(CurrentSector.SectorBoundaryScript))
            {
                if (!pushedEntities.Contains(entity))
                    pushedEntities.Add(entity);

                return;
            }


        }











        public static bool IgnoreStaticGridCheck(MyCubeGrid BiggestGrid)
        {
            //Check to see if entitiy is inside safezone
            if (!BiggestGrid.IsStatic)
                return false;

            if (BiggestGrid.IsStatic && Main.Config.TransferStaticGrids)
                return false;



            return true;
        }







    }
}
