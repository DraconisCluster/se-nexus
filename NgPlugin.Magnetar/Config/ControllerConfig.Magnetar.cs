using System;
using System.IO;
using NexusAPI.Structures;
using PluginSdk;
using Sandbox;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using VRage.Game;
using VRage.Game.ModAPI;

namespace NGPlugin.Config
{
    /// <summary>
    /// Magnetar side of <see cref="ControllerConfig"/>: applies the controller's settings to the dedicated server
    /// config and, through <see cref="WorldSettings"/>, to the world that is about to load.
    /// </summary>
    public static partial class ControllerConfig
    {
        private static string PortRestartMarker => Path.Combine(Main.PluginStorageDir, "NexusPortRestart.txt");

        private static bool ApplyServerConfigs()
        {
            IMyConfigDedicated server = MySandboxGame.ConfigDedicated;

            MyObjectBuilder_SessionSettings settings = new MyObjectBuilder_SessionSettings();
            MovePropertiesAndFields(thisConfig.GameSettings, settings);
            settings.OnlineMode = (MyOnlineModeEnum)(int)thisConfig.GameSettings.OnlineMode;
            settings.GameMode = (VRage.Library.Utils.MyGameModeEnum)thisConfig.GameSettings.GameMode;

            // The server socket is already open. A command line port wins over the config file.
            int openPort = MyDedicatedServerOverrides.Port ?? server.ServerPort;

            server.SessionSettings = settings;
            server.ServerName = thisServer.Name;
            server.WorldName = thisServer.Name;
            server.ServerDescription = thisConfig.ServerDescription;
            server.ServerPort = thisServer.GamePort;
            server.Save();

            WorldSettings.Set(settings, thisServer.Name, thisConfig.ConfiguredMods);

            // Already announced with the old name when the game was created
            MyGameService.GameServer?.SetServerName(thisServer.Name);

            if (thisConfig.EnableWhitelist || thisConfig.SelectedTorchPlugins?.Length > 0)
                Log.Warn("The controller's whitelist and Torch plugin settings are not applied on Magnetar. Set these up in Magnetar.");

            if (openPort == thisServer.GamePort)
                File.Delete(PortRestartMarker);
            else
                RestartForPort(openPort);

            return true;
        }

        /// <summary>
        /// Restarts the server so it opens the port set in the controller. Only once per port: something else, such as
        /// Quasar, may write its own port to the config on every start.
        /// </summary>
        private static void RestartForPort(int openPort)
        {
            string port = thisServer.GamePort.ToString();
            bool alreadyTried = File.Exists(PortRestartMarker) && File.ReadAllText(PortRestartMarker).Trim() == port;

            if (alreadyTried || MyDedicatedServerOverrides.Port != null)
            {
                Log.Fatal($"THIS SERVER RUNS ON PORT {openPort} BUT THE CONTROLLER HAS {port}! PLAYERS CANNOT BE SENT HERE. SET THE SAME PORT WHERE THIS SERVER IS STARTED FROM (COMMAND LINE OR QUASAR)");
                return;
            }

            File.WriteAllText(PortRestartMarker, port);
            Log.Warn($"GAME PORT CHANGED FROM {openPort} TO {port}! RESTARTING!");
            ServerControl.RestartWithoutSaving();
        }
    }
}
