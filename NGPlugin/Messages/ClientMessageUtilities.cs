using NGPlugin.Utilities;
using NLog;
using ProtoBuf;
using Sandbox.ModAPI;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using VRage.Game;

namespace NGPlugin.Messages
{
    public static class ClientMessageUtilities
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();


        [ProtoContract]
        public class ServerMessage
        {
            [ProtoMember(1)]
            public readonly ulong PlayerSteamID;

            [ProtoMember(2)]
            public readonly string ServerIP;

            [ProtoMember(3)]
            public readonly long MessageAuthentication;

            [ProtoMember(4)]
            public bool ClearRenderedGrids = false;

            [ProtoMember(5)]
            public RespawnOption[] Spawns;

            [ProtoMember(6, IsRequired = true)]
            public List<ClientGridBuilder> GridBuilders = new List<ClientGridBuilder>();

            public ServerMessage(ulong SteamID, string Server, long Authentication)
            {
                PlayerSteamID = SteamID;
                ServerIP = Server;
                MessageAuthentication = Authentication;
            }

            public ServerMessage() { }
        }


        [ProtoContract]
        public class RespawnOption
        {
            [ProtoMember(1)]
            public long RespawnGridID;

            [ProtoMember(2)]
            public long RespawnBlockID;


            public RespawnOption() { }
        }

        [ProtoContract]
        public class ClientGridBuilder
        {
            [ProtoMember(1, IsRequired = true)]
            public List<MyObjectBuilder_CubeGrid> Grids = new List<MyObjectBuilder_CubeGrid>();


            public ClientGridBuilder() { }
        }



        
        public static void SendGridToClient(List<GridBuilder> Grids, long SelectedGrid, ulong SteamID)
        {

            Stopwatch Timer = new Stopwatch();
            Timer.Start();

            ServerMessage Message = new ServerMessage(SteamID, "Req", 0);
            List<ClientGridBuilder> ClientData = new List<ClientGridBuilder>();


            GridBuilder Builder = Grids.FirstOrDefault(x => x.ContainedEntitys.Contains(SelectedGrid));
            if (Builder == null || Builder.New == false)
                return;

            Log.Warn($"Sending Grids to client {Builder == null} | {Builder.New == false} | {Builder.Grids.Count}");
            Builder.New = false;


            ClientGridBuilder Data = new ClientGridBuilder();
            Data.Grids = Builder.Grids;
            ClientData.Add(Data);


            Message.GridBuilders = ClientData;
            MyAPIGateway.Multiplayer.SendMessageTo(2935, MyAPIGateway.Utilities.SerializeToBinary(Message), SteamID);

            Timer.Stop();
            Log.Warn("Sending Grids to " + SteamID + " took: " + Timer.ElapsedMilliseconds + "ms Total Grids Sent: " + ClientData.Count);
        }


        private static List<MyObjectBuilder_CubeGrid> EnumerateGridEntities(List<byte[]> Data)
        {

            List<MyObjectBuilder_CubeGrid> Return = new List<MyObjectBuilder_CubeGrid>();
            foreach (var Grid in Data)
            {
                MyObjectBuilder_CubeGrid Deserialized = EntitySerializer.DeserializeOB<MyObjectBuilder_CubeGrid>(Grid);
                if (Deserialized == null || Deserialized.CubeBlocks == null || Deserialized.CubeBlocks.Count == 0)
                    continue;

                Return.Add(Deserialized);
            }

            return Return;
        }
    }

}
