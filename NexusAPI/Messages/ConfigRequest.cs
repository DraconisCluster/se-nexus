using NexusAPI.ConfigAPI;
using NexusAPI.Networking;
using NexusAPI.Scripts;
using ProtoBuf;
using System;

namespace NexusAPI.Messages
{
    [ProtoContract]
    public class ConfigRequest : MessageBase
    {

        [ProtoMember(5, IsRequired = true)]
        public ClusterData[] _clusterAPIs = Array.Empty<ClusterData>();

        [ProtoMember(10, IsRequired = true)]
        public ServerData[] _serverAPIs = Array.Empty<ServerData>();

        [ProtoMember(15, IsRequired = true)]
        public SectorData[] _sectorAPIs = Array.Empty<SectorData>();

        [ProtoMember(20, IsRequired = true)]
        public ConfigGroupData[] _configGroupAPIs = Array.Empty<ConfigGroupData>();

        [ProtoMember(25, IsRequired = true)]
        public GateData[] _gateAPIs = Array.Empty<GateData>();

        [ProtoMember(30, IsRequired = true)]
        public AllScriptsMsg _allScripts = null;

        [ProtoMember(35, IsRequired = false)]
        public WarpData[] _warpAPIs = Array.Empty<WarpData>();

        public ConfigRequest() { }
    }


}
