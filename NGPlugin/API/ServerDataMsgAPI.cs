using NexusAPI.ConfigAPI;
using ProtoBuf;
using System.Collections.Generic;

namespace NGPlugin.API
{
    [ProtoContract]
    public class ServerDataMsgAPI
    {
        /* ServerDataMsgAPI Requests all region data from the Nexus Plugin. This data only changes on restart.
         * 
         * 
         */

        [ProtoMember(10)]
        public List<ClusterData> clusters;

        [ProtoMember(20)]
        public List<ServerData> servers;

        [ProtoMember(30)]
        public List<SectorData> sectors;

        [ProtoMember(40)]
        public byte thisServerID;

        [ProtoMember(50)]
        public byte thisClusterID;

        [ProtoMember(60)]
        public List<GateData> gates;


    }
}
