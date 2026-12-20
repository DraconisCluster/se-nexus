using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using SpaceEngineers.Game.Entities.Blocks;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Timers;
using VRage.Utils;

namespace NGPlugin.LobbySystems
{
    public class SpawnPadSync : SyncBase
    {
        private static readonly Timer SpawnTimer = new Timer(1000);
        private static readonly ConcurrentDictionary<ulong, SpawnTimer> QueuedPlayers = new ConcurrentDictionary<ulong, SpawnTimer>();
        // Written from parallel world-load threads via OnEntityCreate
        private static readonly ConcurrentDictionary<long, SpawnPad> RegisteredPads = new ConcurrentDictionary<long, SpawnPad>();
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private static readonly MyStringHash SpawnPadHash = MyStringHash.GetOrCompute("SpawnPadSingle");

        public SpawnPadSync()
        {
            SpawnTimer.AutoReset = false;
            SpawnTimer.Elapsed += OnSpawnTimerElapsed;
            SpawnTimer.Start();

            MyEntities.OnEntityCreate += OnEntityCreate;
            MyEntities.OnEntityDelete += OnEntityDelete;
        }

        private void OnEntityDelete(VRage.Game.Entity.MyEntity entity)
        {
            try
            {
                if (entity is MyButtonPanel panel && panel.BlockDefinition.Id.SubtypeId == SpawnPadHash)
                {
                    RegisteredPads.TryRemove(panel.EntityId, out _);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to unregister spawn pad.");
            }
        }

        private void OnEntityCreate(VRage.Game.Entity.MyEntity entity)
        {
            // Never let an exception escape here: it aborts entity init and fails the whole world load.
            try
            {
                if (entity is MyButtonPanel panel && panel.BlockDefinition.Id.SubtypeId == SpawnPadHash)
                {
                    RegisteredPads[panel.EntityId] = new SpawnPad(panel);
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to register spawn pad.");
            }
        }

        private void OnSpawnTimerElapsed(object sender, ElapsedEventArgs e)
        {
            if (QueuedPlayers.IsEmpty)
            {
                SpawnTimer.Start();
                return;
            }

            const int disappearTime = 975;
            const int spawnTime = 5;

            foreach (var (steamID, timer) in QueuedPlayers)
            {
                if (timer.Countdown < spawnTime)
                {
                    MyVisualScriptLogicProvider.ShowNotification($"Spawning at {timer.TargetPad.Name} in {spawnTime - timer.Countdown}", disappearTime, "White", timer.PlayerID);
                    timer.Countdown++;
                    continue;
                }

                try
                {
                    QueuedPlayers.TryRemove(steamID, out _);
                    timer.TargetPad.Spawn(steamID, timer.PlayerID);
                }
                catch (Exception ex)
                {
                    Log.Fatal(ex);
                }
            }

            // Reset Timer
            SpawnTimer.Start();
        }

        public override void Stop()
        {
            MyEntities.OnEntityCreate -= OnEntityCreate;
            MyEntities.OnEntityDelete -= OnEntityDelete;

            SpawnTimer.Stop();

            base.Stop();
        }

        public static void SpawnPadClicked(MyButtonPanel panel, ulong steamID, long playerID)
        {
            if (QueuedPlayers.ContainsKey(steamID))
            {
                QueuedPlayers.TryRemove(steamID, out _);
                MyVisualScriptLogicProvider.ShowNotification("Spawning Canceled!", 2000, "Red", playerID);
            }
            else
            {
                if (!RegisteredPads.TryGetValue(panel.EntityId, out var pad))
                    return;

                if (pad.CanSpawn(steamID, playerID))
                {
                    var timer = new SpawnTimer
                    {
                        TargetPad = pad,
                        PlayerSteamID = steamID,
                        PlayerID = playerID,
                        Countdown = 0
                    };

                    QueuedPlayers.TryAdd(steamID, timer);
                }
            }
        }
    }
}
