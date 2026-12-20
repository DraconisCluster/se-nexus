using NGPlugin.BoundarySystem;
using NGPlugin.Config;
using NGPlugin.Messages;
using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.Game;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using SpaceEngineers.Game.Entities.Blocks;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using VRage.Game.ModAPI;
using NGPlugin.Scripts;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.LobbySystems
{
    [ProtoContract]
    public class SpawnPad
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static Guid StorageGUID = new Guid("9416E3EB-216D-493D-914D-98AA90E88FB1");


        public string Name;


        private MyButtonPanel panel;
        private static Regex RegCustomData = new Regex(":(.*)");

        string PrefabName { get; set; }
        string ScriptName;
        int TargetServerID { get; set; }
        public int MaxPlayers;
        public int MinPlayers;
        public int MaxSpawnsForPlayer;
        public double SpawnTimer;
        public string CustomSpawnData;
        public MyPromoteLevel MinimumRole;

        bool isSinglePad = false;


        [ProtoMember(1, IsRequired = true)]
        public Dictionary<ulong, PlayerPadUse> PlayerUses = new Dictionary<ulong, PlayerPadUse>();

        [ProtoMember(2)]
        public int TotalSpawnsCount = 0;

        public SpawnPad(MyButtonPanel panel)
        {

            this.Name = panel.CustomName.ToString();
            this.panel = panel;

            try
            {


                if (!LoadData())
                    SaveData();


                if (string.IsNullOrEmpty(panel.CustomData))
                {
                    AsyncInvoke.InvokeAsync(() => { panel.CustomData = "PrefabName:\r\nScriptName:\r\nToServerID:10\r\nMinPlayers:0\r\nMaxPlayers:0\r\nMaxSpawnsForPlayer:0\r\nSpawnTimer (min):0\r\nMinRole:None\r\nCustomData:"; });
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex);
            }
        }


        public SpawnPad() { }

        private void getConfigs()
        {

            MatchCollection Collection = RegCustomData.Matches(panel.CustomData);

            PrefabName = Collection[0].Groups[1].Value;

            ScriptName = Collection[1].Groups[1].Value;
            TargetServerID = TryParseInt(Collection[2].Groups[1].Value);
            MinPlayers = TryParseInt(Collection[3].Groups[1].Value);
            MaxPlayers = TryParseInt(Collection[4].Groups[1].Value);

            MaxSpawnsForPlayer = TryParseInt(Collection[5].Groups[1].Value);
            SpawnTimer = TryParseDouble(Collection[6].Groups[1].Value);

            if (!string.IsNullOrEmpty(Collection[7].Groups[1].Value))
            {
                try
                {
                    MinimumRole = (MyPromoteLevel)Enum.Parse(typeof(MyPromoteLevel), Collection[7].Groups[1].Value);
                }
                catch (Exception _)
                {
                    MinimumRole = MyPromoteLevel.None;
                    Log.Error($"MyPromoteLevel: '{Collection[7].Groups[1].Value}' was not in correct format for pad {Name}!");
                }
            }

            CustomSpawnData = Collection[8].Groups[1].Value;
        }


        public async void Spawn(ulong steamID, long playerID)
        {
            getConfigs();

            ScriptSpawnMessage Message = new ScriptSpawnMessage();
            Message.ToServerID = (byte)TargetServerID;
            Message.PrefabName = PrefabName;
            Message.ScriptName = ScriptName;
            Message.FromServerID = RegionHandler.ThisServer.ServerID;
            Message.ContainedPlayers = new List<ulong>() { steamID };
            Message.UsedPad = new SpawnPadAPI(this);
            Message.PadCustomData = CustomSpawnData;

            if (TargetServerID <= 0)
                Message.ReturnToLastServer = true;


            if (!await ScriptedSpawnSystem.LocalSpawnPad(Message))
                return;

            AddPlayerUses(new List<ulong>() { steamID });
            SaveData();
        }


        private int TryParseInt(string Input)
        {
            try
            {
                int result = Int32.Parse(Input);
                return result;
            }
            catch (Exception _)
            {
                Log.Error($"String '{Input}' was not in correct format for Int32 on pad {Name}");
                return 0;
            }

        }

        private double TryParseDouble(string Input)
        {
            try
            {
                double result = Double.Parse(Input);
                return result;
            }
            catch (Exception _)
            {
                Log.Error($"String '{Input}' was not in correct format for double on pad {Name}");
                return 0;
            }

        }

        public PlayerPadUse GetPlayerFromPad(ulong Player)
        {
            if (PlayerUses.ContainsKey(Player))
            {
                if (true)
                    Log.Info($"{Player} has used this pad {PlayerUses[Player].Count} times! TotalCount: {TotalSpawnsCount}");

                return PlayerUses[Player];
            }
            else
            {
                return null;
            }
        }

        public void AddPlayerUses(List<ulong> Players)
        {

            foreach (var Player in Players)
            {

                if (PlayerUses.ContainsKey(Player))
                {
                    PlayerUses[Player].Count++;
                    PlayerUses[Player].LastUse = DateTime.Now;

                    Log.Warn("Adding new player user!");
                }
                else
                {

                    PlayerPadUse Use = new PlayerPadUse(Player);
                    PlayerUses.Add(Player, Use);

                    Log.Warn("Creating new player user!");
                }

                TotalSpawnsCount++;
            }
        }

        public bool LoadData()
        {
            if (panel.Storage == null || !panel.Storage.ContainsKey(StorageGUID))
            {
                panel.Storage = new MyModStorageComponent();

                var newByteData = MyAPIGateway.Utilities.SerializeToBinary(this);
                var base64string = Convert.ToBase64String(newByteData);
                panel.Storage[StorageGUID] = base64string;

                return true;
            }


            if (panel.Storage != null && panel.Storage.ContainsKey(StorageGUID))
            {
                string Data = panel.Storage[StorageGUID];
                byte[] SavedData = Convert.FromBase64String(Data);

                try
                {
                    SpawnPad OldConfigs = MyAPIGateway.Utilities.SerializeFromBinary<SpawnPad>(SavedData);
                    if (OldConfigs == null)
                        return true;

                    this.PlayerUses = OldConfigs.PlayerUses;
                    this.TotalSpawnsCount = OldConfigs.TotalSpawnsCount;
                    return true;

                }
                catch (Exception Ex)
                {
                    return false;
                }

            }

            return false;
        }

        public void SaveData()
        {
            if (panel.Storage == null)
                panel.Storage = new MyModStorageComponent();

            var newByteData = MyAPIGateway.Utilities.SerializeToBinary(this);
            var base64string = Convert.ToBase64String(newByteData);
            panel.Storage[StorageGUID] = base64string;
        }

        public bool CanSpawn(ulong steamID, long playerID)
        {
            getConfigs();

            //Not a valid server
            if (TargetServerID <= 0)
                return true;

            //Move this max server count to nexusAPI?
            if (TargetServerID > 95)
            {
                MyVisualScriptLogicProvider.ShowNotification($"Unable to spawn! Reason: Need a Valid ServerID!", 8000, "White", playerID);
                return false;
            }

            OnlineServerSync onlineSync = SyncBase.GetSync<OnlineServerSync>();
            if (TargetServerID != RegionHandler.ThisServer.ServerID && TargetServerID >= 0 && !onlineSync.TryJoin((byte)TargetServerID, steamID, out OnlineServerSync.FailedJoinMessage msg))
            {
                MyVisualScriptLogicProvider.ShowNotification($"Unable to spawn! Reason: {msg.ToString()}", 8000, "White", playerID);
                return false;
            }

            MyIdentity id = MySession.Static.Players.TryGetIdentity(playerID);
            PlayerPadUse Use = GetPlayerFromPad(steamID);


            ///Log.Warn("CC");
            //Check spawn count limit
            if (Use != null && MaxSpawnsForPlayer != 0 && Use.Count >= MaxSpawnsForPlayer)
            {
                //Message = $"{Player.DisplayName} has reached their spawn limit!"
                MyVisualScriptLogicProvider.ShowNotification($"{id.DisplayName} has reached their spawn limit!", 1000, "White", playerID);
                return false;
            }

            //Check each timer for individual players
            if (Use != null && SpawnTimer != 0 && Use.LastUse + TimeSpan.FromMinutes(SpawnTimer) > DateTime.Now)
            {
                TimeSpan TimeLeft = DateTime.Now - (Use.LastUse + TimeSpan.FromMinutes(SpawnTimer));
                MyVisualScriptLogicProvider.ShowNotification($"{id.DisplayName} has {TimeLeft.ToString(@"hh\:mm\:ss")} left until next spawn use!", 1000, "White", playerID);
                return false;
            }

            return true;
        }


    }
}
