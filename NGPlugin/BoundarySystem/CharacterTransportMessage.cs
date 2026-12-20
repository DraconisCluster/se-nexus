using NexusAPI.Networking;
using NexusAPI.Structures;
using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using System;
using System.Threading;
using VRage.Game;
using VRage.Utils;
using VRageMath;
using NGPlugin.Config;
using NGPlugin.SyncComponents.Servers;

namespace NGPlugin.BoundarySystem
{
    [ProtoContract]
    public class CharacterTransportMessage : MessageBase
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        [ProtoMember(2)]
        public string DisplayName;

        [ProtoMember(4)]
        public PlayerItem Player;

        private MyIdentity Identity;
        private MyPlayer.PlayerId ID;

        public CharacterTransportMessage() { }

        



        public static void SendCharacterToServer(MyCharacter ExistingCharacter, ServerAPI server, Vector3D? position = null)
        {
            if (!position.HasValue)
            {
                position = ExistingCharacter.PositionComp.GetPosition();
            }

            // If target server is the same as current server, just teleport the character
            if (server.ServerID == RegionHandler.ThisServer.ServerID)
            {
                MatrixD worldMatrix = ExistingCharacter.WorldMatrix;
                worldMatrix.Translation = position.Value;
                ExistingCharacter.Teleport(worldMatrix);
                Log.Info($"Character {ExistingCharacter.DisplayName} teleported to {position}");
                return;
            }

            // Cross-server transfer
            CharacterTransportMessage msg = new CharacterTransportMessage();

            MyPlayer.PlayerId PlayerID = ExistingCharacter.GetClientIdentity();
            MyIdentity PlayerIdentity = ExistingCharacter.GetIdentity();

            msg.DisplayName = ExistingCharacter.DisplayName;
            msg.Player = new PlayerItem(PlayerIdentity.DisplayName, PlayerID.SteamId, PlayerIdentity.IdentityId, ExistingCharacter.GetObjectBuilder() as MyObjectBuilder_Character, position.Value);
            PlayerTransportSync.SendPlayerTo(PlayerID.SteamId, server.ServerID);


            msg.Publish(MessageType.CharacterTransport, server.ServerID);
        }

        public bool TrySpawn()
        {
            
            Log.Fatal($"Attempting to spawn character {DisplayName} @ {Player.Position}");
            ID = new MyPlayer.PlayerId(Player.SteamID, 0);
            if (MySession.Static.Players.IsPlayerOnline(ref ID))
            {
                Log.Info("Somehow got character spawn message when player is online. discarding");
                return false;
            }


            Identity = MySession.Static.Players.TryGetPlayerIdentity(ID);

            try
            {
                MyObjectBuilder_Character MyCharacter = Player.CharacterBuilder;
                MyCharacter.EntityId = 0L; //Is this even needed?



                if (Thread.CurrentThread != MyUtils.MainThread)
                {
                    AsyncInvoke.InvokeAsync(() => Player.TrySpawnCharacter(out _));
                }
                else
                {
                    if(!Player.TrySpawnCharacter(out _))
                        return false;
                }


                if (RegionHandler.ThisServer.SectorType == NexusAPI.ConfigAPI.ServerType.SyncedSectored)
                    InfoProviderComponent.ProvideSectorInfo(Player.Position, Player.SteamID);

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex);
                return false;
            }
        }


        



    }

    

}
