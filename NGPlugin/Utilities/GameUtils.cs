using NLog;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities;
using Sandbox.Game.Screens.Helpers;
using Sandbox.Game.World;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using VRage.Utils;
using VRageMath;
using Sandbox.Game.Entities.Blocks;
using System.Collections.Concurrent;
using VRage.Groups;
using Sandbox.Game.Multiplayer;
using System.Reflection;
using HarmonyLib;
using VRage.Collections;
using NGPlugin.BoundarySystem;
using System.Threading.Tasks;
using System.Windows.Media;
using VRage.Game;

namespace NGPlugin.Utilities
{
    public static class GameUtils
    {
        private static MethodInfo OnSetPlayerDeadSuccess;
        private static MethodInfo SetPlayerDeadInternal;
        private static MethodInfo RemoveControlledEntityInternal;
        private static MethodInfo OnControlChangedSuccess;
        private static FieldInfo ControlledEntities;

        static GameUtils()
        {
            SetPlayerDeadInternal = AccessTools.Method(typeof(MyPlayerCollection),"SetPlayerDeadInternal");
            OnSetPlayerDeadSuccess = AccessTools.Method(typeof(MyPlayerCollection),"OnSetPlayerDeadSuccess");
            OnControlChangedSuccess = AccessTools.Method(typeof(MyPlayerCollection), "OnControlChangedSuccess");
            RemoveControlledEntityInternal = AccessTools.Method(typeof(MyPlayerCollection), "RemoveControlledEntityInternal");
            ControlledEntities = AccessTools.Field(typeof(MyPlayerCollection), "m_controlledEntities");
        }


        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static void SendGps(Vector3D Position, string Name, string Description, long EntityID, VRageMath.Color color = default)
        {
            MyGps myGps = new MyGps();
            myGps.ShowOnHud = true;
            myGps.Coords = Position;
            myGps.Name = Name;
            myGps.Description = Description;
            myGps.AlwaysVisible = true;

            MyGps gps = myGps;


            if(color == default)
                gps.GPSColor = VRageMath.Color.Yellow;
            else
                gps.GPSColor = color;


            MySession.Static.Gpss.SendAddGpsRequest(EntityID, ref gps, 0L, true);
        }


        public static async Task ClearSavedCharacters(long IdentityID)
        {
            try
            {
                MyIdentity PlayerIdentity = MySession.Static.Players.TryGetIdentity(IdentityID);
                if (PlayerIdentity == null)
                    return;



                Thread CurrentThread = Thread.CurrentThread;
                if (CurrentThread != MyUtils.MainThread)
                {
                    await AsyncInvoke.InvokeAsync(() => ClearSavedCharacters(PlayerIdentity));
                    return;
                }

                ClearSavedCharacters(PlayerIdentity);


            }
            catch (Exception ex)
            {
                Log.Fatal(ex);
            }
        }

        public static void ClearSavedCharacters(ulong SteamID)
        {

            MyIdentity IdentityID = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(SteamID));

            if (IdentityID == null)
                return;


            ClearSavedCharacters(IdentityID);
        }

        public static void ClearSavedCharacters(List<ulong> SteamIDs)
        {

            Thread CurrentThread = Thread.CurrentThread;
            if (CurrentThread != MyUtils.MainThread)
            {
                AsyncInvoke.InvokeAsync(() => ClearSavedCharacters(SteamIDs));
                return;
            }

            foreach (ulong SteamID in SteamIDs)
            {
                MyIdentity IdentityID = MySession.Static.Players.TryGetPlayerIdentity(new MyPlayer.PlayerId(SteamID));

                if (IdentityID == null)
                    continue;

                ClearSavedCharacters(IdentityID);
            }
        }

        public static void ClearSavedCharacters(MyIdentity PlayerIdentity)
        {
            try
            {


                if (PlayerIdentity == null)
                    return;



                int RemovedAmount = 0;

                if (PlayerIdentity.Character != null)
                {
                    RemoveCharacter(PlayerIdentity.Character);
                    RemovedAmount++;
                }

                HashSet<long>.Enumerator enumerator = PlayerIdentity.SavedCharacters.GetEnumerator();
                while (enumerator.MoveNext())
                {
                    MyCharacter entity;
                    if (MyEntities.TryGetEntityById(enumerator.Current, out entity, true) && (!entity.Closed || entity.MarkedForClose) && entity.InScene)
                    {


                        RemovedAmount++;
                        RemoveCharacter(entity);
                    }
                }

                enumerator.Dispose();

                // Check for any characters in the world that belong to this identity
                foreach (MyCharacter character in MyEntities.GetEntities().OfType<MyCharacter>())
                {
                    if (character.ControlSteamId == 0)
                        continue;

                    // Check if character belongs to this identity by comparing identity IDs
                    long characterIdentityId = character.GetPlayerIdentityId();
                    if (characterIdentityId == PlayerIdentity.IdentityId && !character.Closed && !character.MarkedForClose)
                    {
                        RemovedAmount++;
                        RemoveCharacter(character);
                    }
                }

                Log.Info($"Cleared {RemovedAmount} characters for player {PlayerIdentity.DisplayName}", Brushes.Coral);
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }

        public static void WipeProjectors(IEnumerable<MyObjectBuilder_CubeGrid> grids, bool mainLevel = false, bool ClearAll = false)
        {
            foreach (var grid in grids)
            {
                foreach (var block in grid.CubeBlocks)
                {
                    if ((block is MyObjectBuilder_ProjectorBase projector) && projector.ProjectedGrids != null && projector.ProjectedGrids.Count > 0)
                    {
                        //Clear all
                        if (ClearAll)
                        {
                            projector.ProjectedGrids.Clear();
                            continue;
                        }


                        if (mainLevel)
                        {
                            WipeProjectors(projector.ProjectedGrids, false);
                        }
                        else
                        {
                            projector.ProjectedGrids.Clear();
                        }
                    }
                }
            }
        }

        public static void ClearAllCharactersBeforeSpawn(List<PlayerItem> AllPlayers)
        {

            Log.Info($"Attempting to clear {AllPlayers.Count} player characters", Brushes.Coral);

            foreach (PlayerItem P in AllPlayers)
            {

                MyIdentity id = MySession.Static.Players.TryGetIdentity(P.IdentityID);
                if (id == null)
                    continue;

                ClearSavedCharacters(id);
            }

            return;
        }


        private static void RemoveCharacter(MyCharacter Character)
        {
            if (Character.Parent is MyCryoChamber || Character.Parent is MyCockpit)
            {
                (Character.Parent as MyCockpit).RemovePilot();
            }

            Character.Close();
        }




        public static List<MyCubeGrid> FindGrids(long EntityID)
        {

            List<MyCubeGrid> grids = new List<MyCubeGrid>();
            ConcurrentBag<MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group> groups;
            groups = FindGridGroup(EntityID);


            foreach (var group in groups)
            {
                foreach (var node in group.Nodes)
                {

                    MyCubeGrid grid = node.NodeData;


                    if (grid.Physics == null)
                        continue;

                    grids.Add(grid);
                }
            }

            return grids;
        }

        public static ConcurrentBag<MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group> FindGridGroup(long EntityID)
        {

            ConcurrentBag<MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group> groups = new ConcurrentBag<MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Group>();
            ParallelTasks.Parallel.ForEach(MyCubeGridGroups.Static.Physical.Groups, group =>
            {
                foreach (MyGroups<MyCubeGrid, MyGridPhysicalGroupData>.Node groupNodes in group.Nodes)
                {

                    MyCubeGrid grid = groupNodes.NodeData;

                    if (grid.Physics == null)
                        continue;

                    /* Gridname is wrong ignore */
                    if (grid.EntityId != EntityID)
                        continue;

                    groups.Add(group);
                }
            });

            return groups;
        }

        public static void SpawnIntoCharacter(MyPlayer.PlayerId PlayerID, MyCharacter newCharacter)
        {

            // Check if player is online first
            MyPlayer onlinePlayer = MySession.Static.Players.GetPlayerById(PlayerID);
            if (onlinePlayer != null)
            {
                // If player is online, force them to take control of the character
                // This properly re-registers character control on the server side
                
                if (Main.Config.debugMode)
                    Log.Info($"Player {onlinePlayer.DisplayName} is online, taking control of character {newCharacter.DisplayName}");
            }

            // If player is offline, use the respawn/spawn path
            MyIdentity Identity = MySession.Static.Players.TryGetPlayerIdentity(PlayerID);
            if (Identity == null)
                return;

            //Set the identity new character
            Identity.ChangeCharacter(newCharacter);

            //Prevents trash collector from grabbing characters
            Identity.LastLogoutTime = DateTime.Now;
            Identity.LastLoginTime = DateTime.Now - TimeSpan.FromSeconds(5);
            //SetPlayerDeadInternal



            Identity.SetDead(false);

            GameEvents.RaiseStaticEvent<ulong, int, bool, bool>(OnSetPlayerDeadSuccess, PlayerID.SteamId, PlayerID.SerialId, false, false);

            if (Main.Config.debugMode)
                Log.Info($"Reviving player {Identity.DisplayName}!");

        }

        private static void setControlledEntity(MyPlayer.PlayerId playerID, MyIdentity Identity, MyCharacter character)
        {

            if (character.Parent is MyCockpit cockpit)
            {
                RemoveControlledEntityInternal.Invoke(MySession.Static.Players, new object[] { cockpit, true });
                Identity.ChangeCharacter(cockpit.Pilot);
                CachingDictionary<long, MyPlayer.PlayerId> ids = (CachingDictionary<long, MyPlayer.PlayerId>)ControlledEntities.GetValue(MySession.Static.Players);
                ids.Add(cockpit.EntityId, playerID, true);
                GameEvents.RaiseStaticEvent<ulong, int, long, bool>(OnControlChangedSuccess, playerID.SteamId, playerID.SerialId, cockpit.EntityId, false);
            }
            else
            {
                CachingDictionary<long, MyPlayer.PlayerId> ids = (CachingDictionary<long, MyPlayer.PlayerId>)ControlledEntities.GetValue(MySession.Static.Players);
                ids.Add(character.EntityId, playerID, true);
                GameEvents.RaiseStaticEvent<ulong, int, long, bool>(OnControlChangedSuccess, playerID.SteamId, playerID.SerialId, character.EntityId, false);
            }
        }

        public static IEnumerable<MyPlayer> GetAllRealPlayers(this MyPlayerCollection players)
        {
            //cant believe this
            foreach (MyPlayer p in players.GetOnlinePlayers())
            {
                if (p.IsBot || string.IsNullOrEmpty(p.DisplayName) || p.Id.SteamId == Sync.MyId)
                    continue;

                yield return p;
            }
        }


        private static readonly List<ulong> RequiredMods = new List<ulong>();
        public static List<VRage.Game.MyObjectBuilder_Checkpoint.ModItem> AddRequiredMods(List<VRage.Game.MyObjectBuilder_Checkpoint.ModItem> ExsitingMods)
        {

            if (false)
            {
                RequiredMods.Add(2475145256);
                ExsitingMods.RemoveAll(x => x.PublishedFileId == 2272613450);
            }
            else
            {
                //Add NexusV3 sync mod
                RequiredMods.Add(3322895374);
                ExsitingMods.RemoveAll(x => x.PublishedFileId == 2475145256 || x.PublishedFileId == 1406994352 || x.PublishedFileId == 2272613450);
            }


            foreach (ulong Mod in RequiredMods)
            {
                VRage.Game.MyObjectBuilder_Checkpoint.ModItem Item = new VRage.Game.MyObjectBuilder_Checkpoint.ModItem(Mod, null);
                if (!ExsitingMods.Any(x => Mod == x.PublishedFileId))
                {
                    ExsitingMods.Add(Item);
                }
            }

            //Remove debug mod

            return ExsitingMods;
        }

        public static bool AreOwnersNPCs(this MyCubeGrid BiggestGrid)
        {
            if (BiggestGrid.BigOwners == null || BiggestGrid.BigOwners.Count == 0)
                return false;

            return BiggestGrid.BigOwners.All(x => MySession.Static.Players.IdentityIsNpc(x));
        }

        public static void TransferAuthorshipAndOwnership(IEnumerable<MyObjectBuilder_CubeGrid> grids, long newOwner)
        {
            /* Loop through all grids and transfer ownership */
            if(newOwner == 0)
            {
                Log.Fatal("SPAWNING GRID FAILED TO FIND OWNER IDENTITYID!");
            }

            foreach (var grid in grids)
            {
                foreach(var block in grid.CubeBlocks)
                {
                    block.BuiltBy = newOwner;
                    block.Owner = newOwner;
                }
            }
        }

        public static void TransferAuthorshipAndOwnership(IEnumerable<MyObjectBuilder_CubeGrid> grids, ulong newOwner)
        {
            long identityID = MySession.Static.Players.TryGetIdentityId(newOwner);
            TransferAuthorshipAndOwnership(grids, identityID);
        }



        /// <summary>
        /// Will get all valid player items from suits and pilots.
        /// </summary>
        /// <returns></returns>
        public static List<PlayerItem> GetCharactersFromGrids(IEnumerable<MyCubeGrid> grids)
        {
            return null;
        }
    }
}
