using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using NexusAPI.ConfigAPI;
using NexusAPI.Structures;
using Sandbox.Engine.Networking;
using Torch.Mod;
using VRage.FileSystem;
using VRage.Game;
using VRage.ObjectBuilders.Private;

namespace NGPlugin.Config
{
    /// <summary>
    /// Replaces the settings, mods and name of a world while it loads. Torch writes them to the world's
    /// Sandbox_config.sbc beforehand; here the file is updated by the next save.
    /// </summary>
    internal static class WorldSettings
    {
        private static MyObjectBuilder_SessionSettings settings;
        private static string name;
        private static List<ulong> mods;

        /// <summary>Without this call, for servers that have no config group, worlds keep their own settings.</summary>
        public static void Set(MyObjectBuilder_SessionSettings settings, string name, IEnumerable<ModItemData> mods)
        {
            WorldSettings.settings = settings;
            WorldSettings.name = name;
            WorldSettings.mods = mods.Select(x => x.modID).ToList();
        }

        public static void Patch(Harmony harmony)
        {
            harmony.Patch(
                AccessTools.Method(typeof(MyLocalCache), nameof(MyLocalCache.LoadWorldConfiguration), new[] { typeof(string), typeof(ulong).MakeByRefType() }),
                // Before ModInjector, which adds the Nexus mod to the list
                postfix: new HarmonyMethod(typeof(WorldSettings), nameof(LoadWorldConfiguration)) { priority = Priority.First });
        }

        private static void LoadWorldConfiguration(ref MyObjectBuilder_WorldConfiguration __result, string sessionPath)
        {
            if (__result == null)
            {
                __result = FromCheckpoint(sessionPath);
                if (__result == null)
                    return;
            }

            if (settings != null)
            {
                __result.Settings = settings;
                __result.SessionName = name;
                __result.Mods = mods.Select(x => new MyObjectBuilder_Checkpoint.ModItem(x, "Steam")).ToList();
            }

            // Torch adds its mod to every world. Clients need it to be sent to another server.
            if (__result.Mods.All(x => x.PublishedFileId != ModCommunication.WorkshopId))
                __result.Mods.Add(new MyObjectBuilder_Checkpoint.ModItem(ModCommunication.WorkshopId, "Steam"));
        }

        /// <summary>For a world without Sandbox_config.sbc, which keeps these in Sandbox.sbc.</summary>
        private static MyObjectBuilder_WorldConfiguration FromCheckpoint(string sessionPath)
        {
            string path = Path.Combine(sessionPath, "Sandbox.sbc");
            if (!MyFileSystem.FileExists(path)
                || !MyObjectBuilderSerializerKeen.DeserializeXML(path, out MyObjectBuilder_Checkpoint checkpoint))
                return null;

            return new MyObjectBuilder_WorldConfiguration
            {
                Settings = checkpoint.Settings,
                Mods = checkpoint.Mods,
                SessionName = checkpoint.SessionName,
                LastSaveTime = checkpoint.LastSaveTime
            };
        }
    }
}
