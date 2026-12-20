using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Messages;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Scripts;
using NGPlugin.Structures;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Character.Components;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.Game.World;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using VRage.Game.Entity;
using VRage.Groups;
using VRageMath;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.BoundarySystem
{
    public class GridJumpIntercept : SyncBase
    {
        private static PropertyInfo jumpSystem;
        // Static because the Harmony patches below are static; set once when the container creates this component.
        private static OnlineServerSync onlineServers;

        public GridJumpIntercept(OnlineServerSync onlineSync)
        {
            onlineServers = onlineSync;
        }
        private static Dictionary<long, List<CharacterJumpStruct>> JumpedGrids = new Dictionary<long, List<CharacterJumpStruct>>();
        private static List<MyEntity> entities = new List<MyEntity>();

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

  

        public override bool ShouldRun()
        {
            return RegionHandler.isSectored;
        }

        public override void Patch(PatchManager patcher)
        {
            jumpSystem = AccessTools.Property(typeof(MyUpdateableGridSystem), "Grid");
            base.Patch(patcher);
        }

        public override void Initialize()
        {
            base.Initialize();
        }

        public override void Started()
        {
            base.Started();
        }

        /* Validate Jump Target */
        [PatchPrefix]
        [PatchAttribute(typeof(MyGridJumpDriveSystem), "OnRequestJumpFromClient")]
        private static bool OnClientJumpRequest(MyGridJumpDriveSystem __instance, Vector3D jumpTarget, long userId, float jumpDriveDelay, long? driveEntityId = null)
        {
            //Failsafe
            if (!RegionHandler.isSectored)
                return true;


            //Return false original method is skipped
            string Warning = string.Empty;
            MyCubeGrid mainGrid = (MyCubeGrid)jumpSystem.GetValue(__instance);

          

            if (!RegionHandler.TryGetSmallestSector(jumpTarget, out TreeNode<SectorAPI> targetSector))
            {
                /* Target Jump is OUTSIDE of general sector. */
                Log.Info($"Aborted jump for user: {userId}. Jump Position Outside of Parent Sector Size!", Brushes.Coral);
                ShowMessage(mainGrid, "Jump Aborted! Target Position is out of bounds!");
                return false;
            }
            else
            {
                /* We have destination. Get Current Sector */
                if(!RegionHandler.TryGetSmallestSector(mainGrid.PositionComp.GetPosition(), out TreeNode<SectorAPI> fromSector))
                {
                    /* Player is jumping from outside the general sector */
                    return true;
                }



                /* Check to make sure our jump target is on a different server */
                if (targetSector.Data.OnServerID == RegionHandler.ThisServer.ServerID)
                    return true;


                bool scriptPassed = true;
                string scriptfailure = string.Empty;
                if(ScriptCompiler.TryGetScript(fromSector.Data.SectorBoundaryScript, out CompiledScriptAPI script))
                {
                    (scriptPassed, scriptfailure) = script.CompiledObject.CanGridsJumpSector(fromSector.Data, targetSector.Data, jumpTarget, userId, mainGrid);

                    if (!scriptPassed)
                    {
                        /* Show client failure */
                        Log.Info($"Aborted jump for user: {userId} - {scriptfailure}", Brushes.Coral);
                        ShowMessage(mainGrid, "Jump Aborted! Target Position is out of bounds!");
                        return false;
                    }
                }



                /* Check to see if target server is online */
                if(!onlineServers.TryGetOnlineServer(targetSector.Data.OnServerID, out OnlineServer server))
                {
                    /* Throw client warning */
                    Log.Info($"Aborted jump for user: {userId} - Target Server {targetSector.Data.OnServerID} is not online!", Brushes.Coral);
                    ShowMessage(mainGrid, "Jump Aborted! Target Server is not online!");
                    return false;
                }


                /* loop through all players in cockpits to show warning notification */

                /* Get Grid and players around grids and send them to the server */




            }

            return true;
        }


        /* Before Teleportation Happens */
        [PatchPrefix]
        [PatchAttribute(typeof(MyCubeGrid), "Teleport")]
        private static bool PerformJump_Pre(MyCubeGrid __instance, MatrixD worldMatrix, object source = null, bool ignoreAssert = false)
        {
            //Failsafe & config check
            if (!RegionHandler.isSectored || !Main.Config.EnableGridJumpWithSuits)
                return true;

            RegionHandler.TryGetSmallestSector(worldMatrix.Translation, out var SmallestNode);
            if(SmallestNode != null && SmallestNode.Data.OnServerID != RegionHandler.ThisServer.ServerID)
            {
                /* We are jumping to another server, so we can just collect the grids and request transfer */

                List<MyCubeGrid> ConnectedGrids = new List<MyCubeGrid>();
                __instance.GetConnectedGrids(VRage.Game.ModAPI.GridLinkTypeEnum.Physical, ConnectedGrids);

                TransportSync.RequestGridTransfer(ConnectedGrids, __instance, SmallestNode.Data.ParentServer, worldMatrix.Translation, false, false);
                return false; //Skip original method, we are handling the jump ourselves
            }
            else
            {
                /* We are jumping within the same server. so use the default grid collection for player jump with suits */


                //Clear any random memory
                entities.Clear();

                List<CharacterJumpStruct> transportingPlayers = new List<CharacterJumpStruct>();
                MyOrientedBoundingBoxD obb = new MyOrientedBoundingBoxD(__instance.PositionComp.LocalAABB, __instance.WorldMatrix);

                MyGamePruningStructure.GetAllEntitiesInOBB(ref obb, entities);

                /* Loop through all entities in grid bounds */
                foreach (MyEntity entity in entities)
                {
                    if (entity is MyCharacter character && character.Parent == null)
                    {
                        CharacterJumpStruct newStruct = new CharacterJumpStruct(character.EntityId, character.PositionComp.WorldMatrixRef - __instance.PositionComp.WorldMatrixRef);
                        transportingPlayers.Add(newStruct);
                    }
                }

                //Clear afterwards too
                entities.Clear();

                if (JumpedGrids.ContainsKey(__instance.EntityId))
                    JumpedGrids.Remove(__instance.EntityId);


                JumpedGrids.Add(__instance.EntityId, transportingPlayers);

            }




            return true;
        }

        /* After Teleportation Happens (Spawn Players in exact same spot */
        [PatchPostfix]
        [PatchAttribute(typeof(MyCubeGrid), "Teleport")]
        private static void PerformJump_Post(MyCubeGrid __instance, MatrixD worldMatrix, object source = null, bool ignoreAssert = false)
        {
            //Failsafe
            if (!RegionHandler.isSectored)
                return;

            if (!Main.Config.EnableGridJumpWithSuits || __instance.Physics == null)
                return;

            if (!JumpedGrids.TryGetValue(__instance.EntityId, out List<CharacterJumpStruct> characters))
                return;

            Vector3 Speed = __instance.Physics.LinearVelocity;
            Vector3 Angular = __instance.Physics.AngularVelocity;

            foreach(CharacterJumpStruct characterJumpStruct in characters)
            {
                MyCharacter T = MyEntities.GetEntityById(characterJumpStruct.CharacterEntityID) as MyCharacter;

                //Might need to change all this later on to make sure the grid is the dampened entity
                T.Components.Get<MyCharacterJetpackComponent>()?.EnableDampeners(true);
                T.Components.Get<MyCharacterJetpackComponent>()?.TurnOnJetpack(true);

                T.Teleport(characterJumpStruct.SpawnPosition + __instance.PositionComp.WorldMatrixRef);
                T.Physics.LinearVelocity = Speed;
                T.Physics.AngularVelocity = Angular;
            }

            JumpedGrids.Remove(__instance.EntityId);

        }


        private static void ShowMessage(MyCubeGrid grid, string message)
        {
            var GridGroups = MyCubeGridGroups.Static.Physical.GetGroup(grid);
            foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node groupNodes in GridGroups.Nodes)
            {
                MyCubeGrid localGrid = groupNodes.NodeData;

                foreach (MySlimBlock item in localGrid.GetBlocks())
                {
                    MyCockpit c = item?.FatBlock as MyCockpit;
                    if (c == null || c?.Pilot == null)
                        continue;

                    MyCharacter Character = c.Pilot;
                    long ID = Character.GetPlayerIdentityId();

                    if (ID != 0 && MySession.Static.Players.IsPlayerOnline(ID))
                    {
                        MyVisualScriptLogicProvider.ShowNotification(message, 10000, "White", ID);
                    }
                }
            }
        }


    }
}
