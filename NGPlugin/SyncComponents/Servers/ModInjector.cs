using HarmonyLib;
using NexusAPI.Attributes;
using NGPlugin.Utilities;
using Sandbox.Engine.Networking;
using System;
using VRage.Game;

namespace NGPlugin.SyncComponents.Servers
{
    public class ModInjector : SyncBase
    {

        [PatchPostfix]
        [PatchAttribute(typeof(MyLocalCache), "LoadWorldConfiguration", new Type[] { typeof(string), typeof(ulong)}, new ArgumentType[] { ArgumentType.Normal, ArgumentType.Out })]
        private static void GetServerCheckpointAsync(ref MyObjectBuilder_WorldConfiguration __result, string sessionPath, ulong sizeInBytes)
        {
            // The world has no Sandbox_config.sbc
            if (__result == null)
                return;

            __result.Mods = GameUtils.AddRequiredMods(__result.Mods);
        }

    }
}
