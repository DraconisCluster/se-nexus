using NLog;
using System;
using System.Reflection;
using Torch.Managers.PatchManager;
using VRage.GameServices;

namespace NGPlugin.GameFixes
{
    public class SendPacketFixComponent : SyncBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static  Type MySteamPeer2Peer = Type.GetType("VRage.Steam.MySteamPeer2Peer, VRage.Steam");


        public override void Patch(PatchManager patcher)
        {

            MethodInfo SendSP = MySteamPeer2Peer.GetMethod("SendPacket", BindingFlags.Public | BindingFlags.Instance);
            patcher.GetPattern(SendSP).Prefixes.Add(Method(nameof(SendSteamPack)));
            base.Patch(patcher);
        }

        private static MethodInfo Method(string v)
        {
            return typeof(SendPacketFixComponent).GetMethod(v, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        }



        private static bool SendSteamPack(ulong remoteUser, byte[] data, int byteCount, MyP2PMessageEnum msgType, int channel)
        {

            if (!Sandbox.Game.Multiplayer.Sync.Clients.TryGetClient(remoteUser, out _))
            {
                if(Main.Config.debugMode)
                    Log.Error("Packet to remote user is not online denying! dafuq?");

                return false;
            }
            else
            {
            }


            return true;
        }

    }
}
