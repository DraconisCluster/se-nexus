using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Sandbox.Game;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.World;

// The parts of Torch's server object the shared code reads, filled in from Magnetar and the game.
namespace Torch.API
{
    public enum ServerState
    {
        Stopped,
        Starting,
        Running,
        Error
    }

    /// <summary>The values match NexusAPI's ServerStatus, which is what the controller receives.</summary>
    public enum TorchGameState
    {
        Creating,
        Created,
        Loading,
        Loaded,
        Unloading,
        Unloaded
    }
}

namespace Torch.API.Managers
{
    /// <summary>Objects looked up by type, as with Torch's managers.</summary>
    public sealed class ManagerContainer
    {
        private readonly Dictionary<Type, object> managers = new Dictionary<Type, object>();

        internal void Add<T>(T manager) where T : class => managers[typeof(T)] = manager;

        /// <summary>Returns the manager, or null if there is none of that type.</summary>
        public T GetManager<T>() where T : class => managers.TryGetValue(typeof(T), out object manager) ? (T)manager : null;
    }
}

namespace Torch.Managers
{
    public sealed class PluginManager
    {
        /// <summary>
        /// Always null: Magnetar loads plugins from DLL files, so the script compiler finds this plugin among the
        /// loaded assemblies and has no plugin zips to read.
        /// </summary>
        public string PluginDir => null;
    }
}

namespace Torch.Server
{
    using Torch.API;
    using Torch.API.Managers;
    using Torch.Managers;

    public sealed class TorchServer
    {
        private readonly Stopwatch uptime = Stopwatch.StartNew();

        public ManagerContainer Managers { get; } = new ManagerContainer();

        public ServerState State { get; internal set; } = ServerState.Starting;
        public bool IsRunning => State == ServerState.Running;
        public TorchGameState GameState { get; internal set; } = TorchGameState.Created;

        public TimeSpan ElapsedPlayTime => TimeSpan.FromSeconds(Math.Floor(uptime.Elapsed.TotalSeconds));
        public int OnlinePlayers => MySession.Static?.Players?.GetOnlinePlayerCount() ?? 0;
        public float SimulationRatio => Math.Min(Sync.ServerSimulationRatio, 1);
        public Version GameVersion { get; }

        /// <summary>The loader's name and version. The controller only displays it.</summary>
        public string TorchVersion { get; }

        internal TorchServer()
        {
            Managers.Add(new PluginManager());

            // 1211018 is 1.211.18
            int game = MyPerGameSettings.BasicGameInfo.GameVersion ?? 0;
            GameVersion = new Version(game / 1000000, game / 1000 % 1000, game % 1000);

            TorchVersion = $"Magnetar {Assembly.GetEntryAssembly()?.GetName().Version}";
        }
    }
}

namespace Torch.Session
{
    using Torch.API.Managers;

    public sealed class TorchSession
    {
        public ManagerContainer Managers { get; } = new ManagerContainer();
    }
}
