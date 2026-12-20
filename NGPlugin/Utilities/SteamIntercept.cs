using HarmonyLib;
using NexusAPI.Attributes;
using NGPlugin.BoundarySystem;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Engine.Networking;
using Sandbox.Game;
using Steamworks;
using System;
using System.Reflection;
using Torch.Managers.PatchManager;

namespace NGPlugin.Utilities
{
    public class SteamIntercept : SyncBase
    {
        private static bool serverStarted = false;
        private static Logger Logger = LogManager.GetCurrentClassLogger();
        private static int PlayerCount = 0;

        private static Type MySteamGameServer = Type.GetType("VRage.Steam.MySteamGameServer, VRage.Steam");


        public override bool ShouldRun()
        {
            return true;
        }

        public override void Started()
        {
            serverStarted = true;
            base.Started();
        }

        public override void Stop()
        {
            serverStarted = false;
        }

        public override void Patch(PatchManager patcher)
        {
            if (RegionHandler.IsLobby)
            {
                MethodInfo StartServerListener = AccessTools.Method(typeof(SteamGameServer), "GetNextOutgoingPacket");
                patcher.GetPattern(StartServerListener).Suffixes.Add(AccessTools.Method(typeof(SteamIntercept), nameof(GetOut)));
            }

            base.Patch(patcher);
        }


        public static void GetOut(byte[] pOut, int cbMaxOut, ref uint pNetAdr, ref ushort pPort)
        {

            byte queryType = pOut[4]; // 0x54 = A2S_INFO, 0x55 = A2S_PLAYER


            //AS2_info
            if (queryType == 0x49)
            {
                int index = 5; // start after header byte (0x49)
                index++; // skip Protocol


                // Skip Name string
                while (pOut[index] != 0) index++;
                index++; // skip null terminator

                // Skip Map string
                while (pOut[index] != 0) index++;
                index++;

                // Skip Folder string
                while (pOut[index] != 0) index++;
                index++;

                // Skip Game string
                while (pOut[index] != 0) index++;
                index++;

                // Skip AppID (short, 2 bytes)
                index += 2;


                
                // Now index points to Players byte
                pOut[index] = (byte)PlayerCount;

                byte players = pOut[index];
            }

        }






        //Used for intercepting mod-data

        [PatchPrefix]
        [PatchAttribute(typeof(MyCachedServerItem), "SendSettingsToSteam")]
        public static bool SendSettingsToSteamMethod()
        {
            return true;
        }


        //Used for intercepting mod data
        [PatchPrefix]
        [PatchAttribute(typeof(MyDedicatedServer), "SendGameTagsToSteam")]
        public static bool SendGameTagsToSteam()
        {

            return true;
            

        }


        [PatchPrefix]
        [PatchAttribute(typeof(MyDedicatedServerBase), "UpdateSteamServerData")]
        private static bool SteamUpdateService()
        {
            // Always allow updates on the lobby
            if (RegionHandler.IsLobby)
                return true;

            // If the plugin configs are loaded and the user explicitly set an override,
            // use HideFromServerList to determine whether to allow Steam updates.
            // If OverrideAutoServerListing is true and HideFromServerList is true -> block updates (return false)
            // If OverrideAutoServerListing is true and HideFromServerList is false -> allow updates (return true)
            try
            {
                var cfg = Main.Config;
                if (cfg != null && cfg.OverrideAutoServerListing)
                {
                    return !cfg.HideFromServerList;
                }
            }
            catch
            {
                // If reading config fails for any reason, fall back to default behavior below
            }

            // Default behavior: if this server is not part of a synced region, allow updates
            if (!RegionHandler.isSynced)
                return true;

            // Otherwise block the original method (prevent automatic steam server data updates)
            return false;
        }



        public static void updatePlayerCount(int count)
        {
            if (!serverStarted || !MyGameService.GameServer.Running || count == PlayerCount)
                return;

            PlayerCount = count;
            MyGameService.GameServer?.SetBotPlayerCount(PlayerCount);
        }






    }
}
