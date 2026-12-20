using NexusAPI.ConfigAPI;
using NexusAPI.Messages;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NGPlugin.Config;
using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using VRage.Game;
using VRage.Game.Entity;
using VRageMath;

namespace NGPlugin.BoundarySystem
{
    [ProtoContract]
    public class GridTransportMessage : MessageBase
    {
        public class GridResult
        {
            public List<MyObjectBuilder_CubeGrid> CubeGridBuilders = new List<MyObjectBuilder_CubeGrid>();
            public List<PlayerItem> AllPlayers = new List<PlayerItem>();
        }

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static Configs Config { get { return Main.Config; } }

        public static event EventHandler<IEnumerable<MyCubeGrid>> gridSpawned;


        [ProtoMember(1, IsRequired = true)]
        private List<MyObjectBuilder_CubeGrid> gridObjects = new List<MyObjectBuilder_CubeGrid>();


        public List<PlayerDef> playerLocations = new List<PlayerDef>();
        private ServerAPI targetServer;


        [ProtoMember(8, IsRequired = true)]
        private List<PlayerItem> allPlayers = new List<PlayerItem>();
        [ProtoMember(10)]
        private Vector3D spawnPosition;
        [ProtoMember(11)]
        private long bigOwner;
        [ProtoMember(12)]
        private bool isNPCGrid;
        [ProtoMember(13)]
        private Vector3 velocity;
        [ProtoMember(14)]
        private Vector3 anglularVelocity;
        [ProtoMember(15, IsRequired = true)]
        private bool SpawnInOriginalPosition = true;



        /* Transfer type. If we are using transfer, or gate or custom 
            1 = Sector Transfer
            2 = Gate Transfer
            3-254 Unclaimed
         */

        [ProtoMember(20)]
        public byte TransferType;

        /* Custom transfer data. We can use this for scripting */
        [ProtoMember(25)]
        private GateData inboundGateData;

        public GateAPI InboundGate
        {
            get
            {
                if (inboundGateData == null)
                    return null;
                return new GateAPI(inboundGateData);
            }
            set
            {
                if (value == null)
                    inboundGateData = null;
                else
                    inboundGateData = value.Serializable;
            }
        }



        public GridTransportMessage() {}

        public GridTransportMessage(ServerAPI server, Vector3D Position, bool NPCGrid, byte transferType = 1, bool SpawnInOriginalPos = true)
        {
            spawnPosition = Position;
            targetServer = server;
            isNPCGrid = NPCGrid;
            TransferType = transferType;
            SpawnInOriginalPosition = SpawnInOriginalPos;
        }

        public void SetGateData(GateAPI gate)
        {
            if (gate == null)
            {
                InboundGate = null;
                return;
            }

            InboundGate = gate;
        }   



        public bool StartTransfer(List<MyCubeGrid> gridGroups, MyCubeGrid biggestGrid)
        {
            if (targetServer.ServerID == RegionHandler.ThisServer.ServerID)
            {
                //If we are simply teleporting the grid
                MatrixD worldMatrix = biggestGrid.WorldMatrix;
                worldMatrix.Translation = spawnPosition;

                biggestGrid.Teleport(worldMatrix);

                if (Main.Config.debugMode)
                {
                    Log.Info("Grid destination is on the same server! Teleporting!");
                }

                //Since we are teleporting, we still need to call the grid spawned event
                gridSpawned.Invoke(this, gridGroups);
                return false;
            }


            prepGridsForTransfer(gridGroups, biggestGrid);

            //Send all players to target server
            PlayerTransportSync.SendPlayersTo(playerLocations);
            Publish(MessageType.GridTransport, targetServer.ServerID);
            return true;
        }




        private void prepGridsForTransfer(List<MyCubeGrid> gridGroups, MyCubeGrid biggestGrid)
        {


            string biggestGridName = biggestGrid.DisplayName;
            velocity = biggestGrid.Physics.LinearVelocity;
            anglularVelocity = biggestGrid.Physics.AngularVelocity;


            if (!TrySerializeGrids(gridGroups, true, out GridResult result))
                return;

            /* Delete any nested grids */
            GameUtils.WipeProjectors(result.CubeGridBuilders, true);


            gridObjects = result.CubeGridBuilders;
            allPlayers = result.AllPlayers;


            long biggestOwner = biggestGrid.BigOwners.FirstOrDefault();
            if(biggestOwner != 0)
            {
                //If out biggest owner doesnt equal 0, then we can backup the grid
            }


            
            StringBuilder Report = new StringBuilder();
            Report.AppendLine($"{biggestGridName} is not in the correct sector! Transporting to [{targetServer.ServerID}] {targetServer.Name}");

            foreach (var Player in allPlayers)
            {
                PlayerDef PlayerSector = PlayerDef.GetPlayerWithDestination(Player.PlayerName, Player.SteamID, Player.IdentityID, targetServer.ServerID);
                playerLocations.Add(PlayerSector);

                Report.AppendLine($"[{Player.PlayerName}:{Player.SteamID} - In Seat: {Player.IsInSeat} - Online: {MySession.Static.Players.IsPlayerOnline(Player.IdentityID)}] ");
            }

            Log.Info(Report.ToString(), Brushes.SpringGreen);
        }



        public bool TrySerializeGrids(List<MyCubeGrid> allGrids, bool close, out GridResult result)
        {
            result = new GridResult();

            //Loop through all grids to get pilots/characters in seats and serialize
            foreach (MyCubeGrid grid in allGrids)
            {
                //Loop through all cockpit blocks
                foreach(MyCockpit cockpit in grid.GetFatBlocks<MyCockpit>())
                {

                    if (cockpit?.Pilot == null)
                        continue;

                    MyCharacter character = cockpit.Pilot;
                    MyIdentity pilotIdentity = character.GetIdentity();

                    if(pilotIdentity == null)
                    {
                        //If the character identity is null then we need to remove it.
                        cockpit.RemovePilot();
                        continue;
                    }
                    
                    pilotIdentity.SavedCharacters.Remove(character.EntityId);
                    Log.Info($"Removed Character {character.EntityId}");

                    PlayerItem item = new PlayerItem(character);

                    //Sanity check
                    if(!result.AllPlayers.Contains(item))
                        result.AllPlayers.Add(item);
                }

                if (!(grid.GetObjectBuilder() is MyObjectBuilder_CubeGrid objectBuilder))
                    throw new ArgumentException(grid.DisplayName + " has a ObjectBuilder thats not for a CubeGrid");

                objectBuilder.AngularVelocity = Vector3.Zero;
                objectBuilder.LinearVelocity = Vector3.Zero;

                result.CubeGridBuilders.Add(objectBuilder);

            }


            //If config for enable jump with suids
            if (Main.Config.EnableGridJumpWithSuits)
            {
                List<PlayerItem> CharactersAroundShip = GetCharactersAroundShip(allGrids);
                result.AllPlayers.AddRange(CharactersAroundShip);
            }

            return true;
        }


        public List<PlayerItem> GetCharactersAroundShip(IEnumerable<MyCubeGrid> grids)
        {
            List<PlayerItem> PlayersAroundShip = new List<PlayerItem>();
            MyOrientedBoundingBoxD obb = grids.getGridsOBB();
            List<MyEntity> allEntities = new List<MyEntity>();
            MyGamePruningStructure.GetAllEntitiesInOBB(ref obb, allEntities);

            MyCubeGrid biggest = grids.getBiggestGrid();

            foreach (var entity in allEntities)
            {
                if (!(entity is MyCharacter character))
                    continue;

                if (character == null || character.Parent != null || character.IsSitting)
                    continue;


                MyIdentity identity = character.GetIdentity();
                if (identity == null || identity.IdentityId == 0)
                {
                    //Invalid character? Im just going to go ahead and close it.
                    character.Close();
                    continue;
                }


                MyObjectBuilder_Character characterBuilder;

                try
                {
                    characterBuilder = (MyObjectBuilder_Character)character.GetObjectBuilder();

                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"Failed to serialize character builder of id {character.ControlSteamId}");
                    continue;
                }


                if (Main.Config.debugMode)
                    Log.Info($"{character.DisplayName} is not in a seat, but is being transported with grid!");



                PlayerItem item = new PlayerItem(character.DisplayName, character.ControlSteamId, character.GetPlayerIdentityId(), characterBuilder, character.PositionComp.GetPosition());
                item.SetInSeat(false, biggest.PositionComp.GetPosition());

                if (character.IsOnLadder)
                {
                    item.SetLadder(character.Ladder.EntityId);
                }


                   

                if (!PlayersAroundShip.Contains(item))
                {
                    PlayersAroundShip.Add(item);
                    identity.SetDead(true);
                    character.Close();
                }




            }

            return PlayersAroundShip;
        }




        /* Grid Spawning */
        #region gridSpawning


        public async Task<bool> trySpawn()
        {
            //Something something about incoming NPC grids

            if (bigOwner != 0)
            {
            }

            ParallelSpawner Spawner = new ParallelSpawner(gridObjects, allPlayers, AfterGridSpawn);
            await Spawner.Start(spawnPosition, SpawnInOriginalPosition);
            

            //Need to fix this
            return true;
        }

        private void AfterGridSpawn(HashSet<MyCubeGrid> SpawnedGrids)
        {
            SpawnCharactersInGrid(SpawnedGrids, allPlayers);
            ReApplyVeloctiy(SpawnedGrids, velocity, anglularVelocity);
            gridSpawned?.Invoke(this, SpawnedGrids);
        }

        public static void ReApplyVeloctiy(HashSet<MyCubeGrid> SpawnedGrids, Vector3 Velocity, Vector3 AnglularVelocity)
        {
            foreach (var Grid in SpawnedGrids)
            {
                if (Grid.Physics == null)
                    continue;

                Grid.Physics.LinearVelocity = Velocity;
                Grid.Physics.AngularVelocity = AnglularVelocity;
            }
        }


        public static void SpawnCharactersInGrid(HashSet<MyCubeGrid> SpawnedGrids, List<PlayerItem> AllPlayers = null)
        {
            //Check to make sure if we need to spawn characters back around the ship

            MyCubeGrid BiggestGrid = SpawnedGrids.getBiggestGrid();

            if (AllPlayers != null)
            {
                foreach (PlayerItem P in AllPlayers)
                {
                    if (P.IsInSeat)
                        continue;

                    Vector3D OriginalCharacterPos = P.Position;
                    Vector3D OriginalGridPos = P.OriginalGridPos;
                    Vector3D NewGridPos = BiggestGrid.PositionComp.GetPosition();

                    // Keep the same offset from grid as before
                    Vector3D localOffset = OriginalCharacterPos - OriginalGridPos;
                    Vector3D newCharacterPos = NewGridPos + localOffset;

   
                    P.SetPlayerPosition(newCharacterPos);

                    Log.Info($"Spawning player {P.PlayerName} back around the ship! Translation: {P.Position}");
                    TransportSync.SpawnCharacterNextToGrid(P, SpawnedGrids.First());
                }
            }

            List<long> allGrids = new List<long>();
            foreach(var grid in SpawnedGrids)
            {
                allGrids.Add(grid.EntityId);
            }


            //Attempt to get block where character was
            foreach (MyCubeGrid CubeGird in SpawnedGrids)
            {
                foreach (MyCubeBlock item in CubeGird.GetFatBlocks())
                {
                    if (!(item is MyCockpit c) || c.Pilot == null)
                        continue;


                    long ID = c.Pilot.GetPlayerIdentityId();
                    if(!PlayerItem.TryLookupIdentity(ID, AllPlayers, out MyIdentity Identity))
                    {
                        Log.Fatal($"Failed to find identity {ID}! Am I out of sync?");
                        continue;
                    }

                    Log.Info($"Ship Pilot {Identity.DisplayName} - [{ID}] entID [{c.Pilot.EntityId}]");

                    //Had an error on the previous line
                    if (MySession.Static.Players.TryGetPlayerId(Identity.IdentityId, out MyPlayer.PlayerId ID2))
                    {
                        Log.Info("Spawning " + Identity.DisplayName + " into their cockpit!", Brushes.Coral);

                        GameUtils.SpawnIntoCharacter(ID2, c.Pilot);
                    }
                }
            }
        }

        public static void RelockAllGear(List<MyObjectBuilder_CubeGrid> GridObjects)
        {
            foreach (var grid in GridObjects)
            {
                foreach (var block in grid.CubeBlocks.OfType<MyObjectBuilder_LandingGear>())
                {
                    block.AutoLock = true;

                    block.IsLocked = false;
                    block.MasterToSlave = null;
                    block.GearPivotPosition = null;
                    block.OtherPivot = null;
                    block.AttachedEntityId = null;
                    block.LockMode = SpaceEngineers.Game.ModAPI.Ingame.LandingGearMode.Unlocked;

                }
            }
        }



        #endregion





    }
}
