using HarmonyLib;
using NexusAPI.Attributes;
using NexusAPI.Networking;
using NexusAPI.Structures;
using NexusAPI.Utilities;
using NGPlugin.BoundarySystem;
using NGPlugin.BoundarySystem.Sectors;
using NGPlugin.Config;
using NGPlugin.Messages;
using NGPlugin.Utilities;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Entities.Planet;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using SpaceEngineers.Game.GUI;
using SpaceEngineers.Game.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Media;
using Torch.Managers.PatchManager;
using VRage;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Network;
using VRageMath;
using static NGPlugin.Messages.ClientMessageUtilities;
using static Sandbox.Game.Multiplayer.MyPlayerCollection;
using static SpaceEngineers.Game.World.MySpaceRespawnComponent;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.SyncComponents.Players
{
    public class RespawnSync : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static bool IgnoreGetRespawn = false;
        public static bool ignoreRespawns = false;

        private static readonly Dictionary<ulong, PlayerSpawnPoints> playerRespawnPoints = new Dictionary<ulong, PlayerSpawnPoints>();
        private static readonly Dictionary<ulong, DateTime> refreshTimerCache = new Dictionary<ulong, DateTime>();
        // Static because the respawn handlers below are static; set once when the container creates this component.
        private static OnlineServerSync serverSync;

        private readonly Configs config;

        public RespawnSync(OnlineServerSync onlineSync, Configs config)
        {
            this.config = config;
            serverSync = onlineSync;
        }

        private static MethodInfo CloseRespawnScreenEvent;
        private static MethodInfo RespawnFailure { get; set; }


        [PatchPostfix]
        [PatchAttribute(typeof(MyTerminalBlock), "OnOwnershipChanged")]
        private static void OwnershipChanged(MyTerminalBlock __instance)
        {
            if (!(__instance is IMySpawnBlock) || !Main.Config.EnableRespawnShare)
                return;

            __instance.CustomData = string.Empty;
        }


          
        //Decides if respawn sync should run
        public override bool ShouldRun()
        {
            return RegionHandler.isSectored && config.EnableRespawnSync;
        }

        public override void Patch(PatchManager patcher)
        {
            RespawnFailure = AccessTools.Method(typeof(MyPlayerCollection), "OnRespawnRequestFailure", new Type[1] { typeof(int) });
            CloseRespawnScreenEvent = AccessTools.Method(typeof(Sandbox.Game.MyVisualScriptLogicProvider), "CloseRespawnScreen");
            base.Patch(patcher);
        }

        public override void Started()
        {
            //On server start, start networking
            NetSubscriber.TrySubscribe(MessageType.RespawnLocationSync, ReceivedMsg);
        }

        private void ReceivedMsg(Msg Received)
        {
            if (!Received.GetMessage(out RespawnRequestMessage msg))
                return;

            // Message is for this server - handle spawn request or spawn data
            if (Received.toServer == ServerID)
            {

                AsyncInvoke.InvokeAsync(() => HandleMessageForThisServer(msg, Received.fromServer));
                return;
            }

            // Broadcast message - check for spawns and reply
            if (Received.toServer == 0 && Received.fromServer != ServerID)
            {
                HandleBroadcastMessage(msg, Received.fromServer);
            }
        }

        private void HandleMessageForThisServer(RespawnRequestMessage msg, byte fromServer)
        {
            if (msg.Spawning)
            {
                // Another server is sending a player to spawn here
                if (Main.Config.debugMode)
                    Log.Info($"{msg.SteamID} requested to spawn at {msg.SpawnPoint} from server {fromServer}");

               
                SpawnPlayerAtRespawnPoint(msg.SteamID, msg.SpawnPoint);
            }
            else
            {
                // Receiving spawn location data from another server
                if (Main.Config.debugMode)
                    Log.Info($"{msg.SteamID} received {msg.RespawnLocations.Count} spawns from server {fromServer}");

                AddReceivedSpawnsToDictionary(msg.SteamID, msg.RespawnLocations, msg.GridBuilder);
            }
        }

        private void HandleBroadcastMessage(RespawnRequestMessage msg, byte fromServer)
        {
            if (Main.Config.debugMode)
                Log.Info($"{msg.SteamID} broadcast respawn request from server {fromServer}");

            CheckForNewSpawnsAndReply(fromServer, msg);
        }

        private void CheckForNewSpawnsAndReply(byte RequestFromServerID, RespawnRequestMessage Data)
        {

            Data.Requesting = false;
            Data.GetRespanws(Data);

            if (Main.Config.debugMode)
                Log.Info($"{Data.SteamID} has {Data.RespawnLocations.Count} new avaliable respawns on this server!");

            if (Data.RespawnLocations.Count == 0)
                return;

            Data.Publish(MessageType.RespawnLocationSync, RequestFromServerID);
        }

        private static void AddReceivedSpawnsToDictionary(ulong SteamID, List<RespawnPointInfo> SpawnPoints, List<GridBuilder> GridBuilders)
        {
            if (SpawnPoints == null || SpawnPoints.Count == 0)
                return;

            if (!playerRespawnPoints.TryGetValue(SteamID, out PlayerSpawnPoints collection))
            {
                collection = new PlayerSpawnPoints();
                playerRespawnPoints[SteamID] = collection;
            }

            // Build set of existing spawn IDs
            HashSet<long> existingSpawnIds = new HashSet<long>(collection.SpawnPoints.Select(sp => sp.MedicalRoomId));

            // Build set of all existing grid entity IDs
            HashSet<long> existingGridEntityIds = new HashSet<long>(
                collection.SpawnableGrids.SelectMany(gb => gb.ContainedEntitys)
            );

            // Add unique spawn points
            collection.SpawnPoints.AddRange(
                SpawnPoints.Where(sp => !existingSpawnIds.Contains(sp.MedicalRoomId))
            );

            // Add unique grid builders (grids that contain at least one new entity)
            collection.SpawnableGrids.AddRange(
                GridBuilders.Where(gb => gb.ContainedEntitys.Any(entityId => !existingGridEntityIds.Contains(entityId)))
            );

            collection.HasNewGrids = true;
        }

        /* Spawn the player at the specified respawn entity */
        public static bool SpawnPlayerAtRespawnPoint(ulong PlayerID, long respawnEntityId)
        {

            MyPlayer.PlayerId id = new MyPlayer.PlayerId(PlayerID, 0);
            MyIdentity myIdentity = MySession.Static.Players.TryGetPlayerIdentity(id);
            MyPlayer player = MySession.Static.Players.GetPlayerById(id);

            if (myIdentity == null)
            {
                Log.Error($"Failed to spawn player {PlayerID}: Identity or Player is null");
                return false;
            }

   

            if (!MyEntities.TryGetEntityById(respawnEntityId, out MyEntity entity))
            {
                Log.Error($"Failed to spawn player {PlayerID}: Respawn entity {respawnEntityId} not found");
                return false;
            }


            MyRespawnComponent myRespawnComponent = (MyRespawnComponent)entity.Components.Get<MyEntityRespawnComponentBase>();
            if (myRespawnComponent == null)
            {
                Log.Error($"Failed to spawn player {PlayerID}: No respawn component on entity {respawnEntityId}");
                return false;
            }

            if (!myRespawnComponent.SpawnWithoutOxygen && myRespawnComponent.GetOxygenLevel() == 0f)
            {
                Log.Warn($"Cannot spawn player {PlayerID}: No oxygen at respawn point");
                return false;
            }

            // Get spawn position and velocity
            MyEntity topMostParent = myRespawnComponent.Entity.GetTopMostParent(null);
            MatrixD spawnMatrix = myRespawnComponent.GetSpawnPosition();
            Vector3 velocity = topMostParent.Physics?.GetVelocityAtPoint(spawnMatrix.Translation) ?? Vector3.Zero;

            // Get character model and color from player identity
            string model = myIdentity.Model;
            Vector3? colorMask = myIdentity.ColorMask == Vector3.Zero ? null : (Vector3?)myIdentity.ColorMask;

            // Clear saved characters
            GameUtils.ClearSavedCharacters(myIdentity.IdentityId);

            // Create the character
            MyCharacter newCharacter = MyCharacter.CreateCharacter(spawnMatrix, velocity, myIdentity.DisplayName, model, colorMask, null, false, false, null, true, myIdentity.IdentityId);

            if (newCharacter == null)
            {
                Log.Error($"Failed to spawn player {PlayerID}: Character creation failed");
                return false;
            }

            // Find free place for character
            float characterRadius = MyRenderComponentBaseExtensions.GetModel(newCharacter.Render).BoundingBox.Size.Length() / 2f * 0.9f;
            Vector3 upDirection = spawnMatrix.Up;
            upDirection.Normalize();
            Vector3 upOffset = upDirection * (characterRadius + 0.01f);

            MatrixD searchMatrix = spawnMatrix;
            searchMatrix.Translation = spawnMatrix.Translation + upOffset;

            Vector3D? freePosition = MyEntities.FindFreePlace(ref searchMatrix, searchMatrix.GetDirectionVector(Base6Directions.Direction.Up), characterRadius, 200, 15, 0.2f);

            if (!freePosition.HasValue)
            {
                freePosition = MyEntities.FindFreePlace(ref searchMatrix, searchMatrix.GetDirectionVector(Base6Directions.Direction.Right), characterRadius, 200, 15, 0.2f);
            }

            if (!freePosition.HasValue)
            {
                freePosition = MyEntities.FindFreePlace(spawnMatrix.Translation + upOffset, characterRadius, 200, 15, 0.2f);
            }

            // Set character position if free place found
            if (freePosition.HasValue)
            {
                spawnMatrix.Translation = freePosition.Value - upOffset;
                newCharacter.PositionComp.SetWorldMatrix(ref spawnMatrix);
            }

            // Spawn the player into the character
            GameUtils.SpawnIntoCharacter(id, newCharacter);

            Log.Info($"Spawned player {myIdentity.DisplayName} ({PlayerID}) at respawn point {respawnEntityId}", Brushes.Coral);
            return true;
        }

        public static void CloseRespawnScreen(ulong PlayerID)
        {
            GameEvents.RaiseStaticEvent(CloseRespawnScreenEvent, new EndpointId(PlayerID), null);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MySpaceRespawnComponent), "GetAvailableRespawnPoints", new Type[] { typeof(long?), typeof(bool), typeof(bool) })]
        private static void GetAvaliableRespawn(ref ClearToken<MyRespawnPointInfo> __result, long? identityId, bool includePublicSpawns, bool cleanupCache)
        {
            if (!identityId.HasValue || !MySession.Static.Players.TryGetPlayerId(identityId.Value, out MyPlayer.PlayerId ID))
                return;

            if (Main.Config.debugMode)
                Log.Info($"{ID.SteamId} requested respawns! Included public: {includePublicSpawns} Spawns Found: [{__result.List.Count}]", Brushes.Coral);

            if (!playerRespawnPoints.TryGetValue(ID.SteamId, out PlayerSpawnPoints spawnData))
            {
                if (Main.Config.debugMode)
                    Log.Info($"{ID.SteamId} has no cross-sector spawn data cached", Brushes.Coral);
                return;
            }

            if (spawnData.SpawnPoints.Count == 0)
            {
                if (Main.Config.debugMode)
                    Log.Info($"{ID.SteamId} has cached data but SpawnPoints list is empty", Brushes.Coral);
                return;
            }

            // Convert serializable spawn points to game format
            List<MyRespawnPointInfo> additionalSpawns = ConvertToGameRespawnPoints(spawnData.SpawnPoints);

            // Filter out duplicates based on MedicalRoomId
            HashSet<long> existingIds = new HashSet<long>(__result.List.Select(sp => sp.MedicalRoomId));
            int addedCount = 0;

            foreach (var spawn in additionalSpawns)
            {
                if (existingIds.Add(spawn.MedicalRoomId))
                {
                    __result.List.Insert(0, spawn);
                    addedCount++;
                }
            }

            if (Main.Config.debugMode)
                Log.Info($"{ID.SteamId} added {addedCount} unique cross-sector spawns (had {spawnData.SpawnPoints.Count} total)", Brushes.Coral);
        }

        private static List<MyRespawnPointInfo> ConvertToGameRespawnPoints(List<RespawnPointInfo> SpawnPoints)
        {
            List<MyRespawnPointInfo> gameRespawnPoints = new List<MyRespawnPointInfo>(SpawnPoints.Count);

            foreach (RespawnPointInfo info in SpawnPoints)
            {
                MyRespawnPointInfo gameSpawnInfo = new MyRespawnPointInfo
                {
                    MedicalRoomGridId = info.MedicalRoomGridId,
                    MedicalRoomId = info.MedicalRoomId,
                    MedicalRoomName = info.MedicalRoomName,
                    MedicalRoomPosition = info.MedicalRoomPosition,
                    MedicalRoomUp = info.MedicalRoomUp,
                    MedicalRoomVelocity = info.MedicalRoomVelocity,
                    OwnerId = info.OwnerId,
                    OxygenLevel = info.OxygenLevel,
                    PrefferedCameraPosition = info.PrefferedCameraPosition
                };
                gameRespawnPoints.Add(gameSpawnInfo);
            }

            return gameRespawnPoints;
        }



        [PatchPostfix]
        [PatchAttribute(typeof(MyGuiScreenMedicals), "RefreshRespawnPointsRequest")]
        private static void RefreshRespawns()
        {
            ulong steamId = MyEventContext.Current.Sender.Value;

            // Admin with UseTerminals flag doesn't need cross-sector spawns
            if (IsAdminWithTerminalAccess(steamId))
                return;

            // Rate limiting - prevent spam requests
            if (!CanRefresh(steamId))
                return;

            if (Main.Config.debugMode)
                Log.Info($"Broadcasting respawn request for: {steamId}");

            // Build and send respawn request to other servers
            RespawnRequestMessage message = new RespawnRequestMessage
            {
                IdentityID = MySession.Static.Players.TryGetIdentityId(steamId),
                includePublicSpawns = true,
                Requesting = true,
                SteamID = steamId
            };

            // Include existing spawns in request to prevent receiving duplicates from other servers
            if (playerRespawnPoints.TryGetValue(steamId, out PlayerSpawnPoints spawnData))
            {
                message.ReceivedSpawns = new List<RespawnPointInfo>(spawnData.SpawnPoints);
                spawnData.HasNewGrids = false;

                // DO NOT clear data here - player hasn't spawned yet!
                // Data will be cleared when they actually spawn in OnRespawnRequest
            }

            message.Publish(MessageType.RespawnLocationSync);
        }

        private static bool CanRefresh(ulong steamId)
        {
            DateTime now = DateTime.Now;

            if (refreshTimerCache.TryGetValue(steamId, out DateTime lastRefresh))
            {
                if (now < lastRefresh.AddSeconds(5))
                    return false;
            }

            refreshTimerCache[steamId] = now;
            return true;
        }

        private static bool IsAdminWithTerminalAccess(ulong steamId)
        {
            return MySession.Static.IsUserAdmin(steamId) &&
                   MySession.Static.RemoteAdminSettings.TryGetValue(steamId, out AdminSettingsEnum settings) &&
                   settings.HasFlag(AdminSettingsEnum.UseTerminals);
        }



        [PatchPrefix]
        [PatchAttribute(typeof(MyReplicationServer), "ReplicableRequest")]
        private static void ReplicableRequest(MyPacket packet)
        {
            // When player clicks on a cross-sector spawn, send the grid data to the client
            long bitPos = packet.BitStream.BitPosition;
            long entityId = packet.BitStream.ReadInt64();
            ulong steamId = packet.Sender.Id.Value;

            packet.BitStream.SetBitPositionRead(bitPos);

            if (Main.Config.debugMode)
                Log.Warn($"{steamId} requested replicable of entity {entityId}");

            if (playerRespawnPoints.TryGetValue(steamId, out PlayerSpawnPoints spawnData) && spawnData.SpawnableGrids.Count > 0)
            {
                ClientMessageUtilities.SendGridToClient(spawnData.SpawnableGrids, entityId, steamId);
            }
        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyPlayerCollection), "OnRespawnRequest", new Type[] { typeof(RespawnMsg) })]
        private static bool OnRespawnRequest(RespawnMsg msg)
        {
            EndpointId ID = MyEventContext.Current.Sender;


            if (Main.Config.debugMode)
                Log.Warn($"Player {ID.Value} Requested respawn at {msg.RespawnEntityId}");


            CloseRespawnScreen(ID.Value);

            //If respawn ship is null, and entity id is 0, this is space suit
            if (string.IsNullOrEmpty(msg.RespawnShipId) && msg.RespawnEntityId == 0)
            {
                //Allow them to spawn in a space suit if they are an admin
                if (MySession.Static.IsUserAdmin(ID.Value))
                    return true;


                if (serverSync.TryJoin(RegionHandler.ThisServer.LobbyServerID, ID.Value, out OnlineServerSync.FailedJoinMessage err))
                {
                    PlayerTransportSync.SendPlayersTo(new List<ulong>() { ID.Value }, RegionHandler.ThisServer.LobbyServerID);
                    Log.Info($"Sending {ID.Value} to ServerID {RegionHandler.ThisServer.LobbyServerID}");
                }
                else
                {
                    Log.Error($"Failed to transfer {ID.Value} to Lobby. Reason: {err}");
                }

                GameEvents.RaiseStaticEvent<int>(RespawnFailure, 0, ID);
                return false;
            }



            //Planet spawn
            MyPlanet P = MyPlanets.GetPlanets().FirstOrDefault(x => x.EntityId == msg.RespawnEntityId);
            if (P != null)
            {
                SectorAPI Target;
                if (!RegionHandler.TryGetSmallestSector(P.PositionComp.GetPosition(), out TreeNode<SectorAPI> SmallestNode))
                    return false;

                Target = SmallestNode.Data;

                if (!serverSync.TryGetOnlineServer(Target.OnServerID, out _))
                {
                    if (Main.Config.debugMode)
                        Log.Warn($"Player {ID.Value} is attempting to spawn on a planet whose sector is offline! Denying!");

                    GameEvents.RaiseStaticEvent<int>(RespawnFailure, 0, ID);
                    return false;
                }
            }


            if (!playerRespawnPoints.TryGetValue(ID.Value, out PlayerSpawnPoints spawnData))
                return true;

            RespawnPointInfo Point = spawnData.SpawnPoints.FirstOrDefault(x => x.MedicalRoomId == msg.RespawnEntityId);

            // Clear player's spawn data after they've selected a spawn point
            playerRespawnPoints.Remove(ID.Value);


            if (Point.OnServerID != 0 && Point.OnServerID != ServerID)
            {
                if(!RegionHandler.TryGetServer(Point.OnServerID, out ServerAPI found))
                {
                    Log.Fatal($"Player {ID.Value} not find target sector of ID {Point.OnServerID}!");
                    GameEvents.RaiseStaticEvent<int>(RespawnFailure, 0, ID);
                    return false;
                }

                RespawnRequestMessage Message = new RespawnRequestMessage();
                Message.SteamID = ID.Value;
                Message.Spawning = true;
                Message.SpawnPoint = Point.MedicalRoomId;
                

                Message.Publish(MessageType.RespawnLocationSync, Point.OnServerID);
                //We also need to send the message to the server telling them on playerjoin to auto spawn them

                if (Main.Config.debugMode)
                    Log.Info($"{ID.Value} selected an out-of-sector grid! Directiing client server {ID.Value}!");




                PlayerTransportSync.SendPlayerTo(ID.Value, found.ServerID);
                return false;
            }
            else
            {

                //We need to tell client mod to yeet client side grids
                ServerMessage Message = new ServerMessage(ID.Value, "Test", 0);
                Message.ClearRenderedGrids = true;
                MyAPIGateway.Multiplayer.SendMessageTo(2935, MyAPIGateway.Utilities.SerializeToBinary(Message), ID.Value);
                return true;
            }
        }





        /*  Patch the following two methods to prevent prefabs from spawning in areas if the location of the server is offline
         * 
         */

        [PatchPostfix]
        [PatchAttribute(typeof(MySpaceRespawnComponent), "FindSpawnPositionAbovePlanetInPredefinedArea")]
        private static void FindSpawnPositionAbovePlanetInPredefinedArea_Postfix(ref object info, ref Vector2 spawnPositionDispersion, ref Vector3D position, ref Vector3 forward, ref Vector3 up)
        {

            position = GetValidSpawnPosition(position);
        }

        [PatchPostfix]
        [PatchAttribute(typeof(MySpaceRespawnComponent), "GetSpawnPositionInSpace")]
        private static void GetSpawnPositionInSpace_Postfix(ref object info, ref Vector3D position, ref Vector3 forward, ref Vector3 up)
        {

            position = GetValidSpawnPosition(position);

        }

        private static Vector3D GetValidSpawnPosition(Vector3D original)
        {
            if(!RegionHandler.isSectored)
                return original;

            if (!RegionHandler.TryGetSmallestSector(original, out var sector) || !serverSync.IsServerOnline(sector.Data.OnServerID))
            {
                //Pick new spawn position on this server;
                BoundingSphereD getFirst = RegionHandler.ThisServer.ChildSectors.First().GetMaxBoundingSphereInside();
                Vector3D? spawn = MyEntities.FindFreePlace(getFirst.Center, 100, 250, 3, 2);

                if (spawn == null) {
                    Log.Fatal("Target spawn position for spawnship was to a sector that was offline. Failed to find a valid position on this server to spawn");
                    return original;
                }

                Log.Info($"Corrected SpawnPosition for OfflineSector: {spawn.ToString()}");
                return spawn.Value;
            }

            return original;
        }

        
    }
}
