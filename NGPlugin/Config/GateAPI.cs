using NexusAPI.ConfigAPI;
using VRageMath;

namespace NGPlugin.Config
{
    public class GateAPI
    {
        private readonly GateData _data;

        public GateAPI(GateData data)
        {
            this._data = data;

            VectorPosition1 = new Vector3D(data.VP1x, data.VP1y, data.VP1z);
            VectorPosition2 = new Vector3D(data.VP2x, data.VP2y, data.VP2z);

            DirectionVector1 = new Vector3D(data.VD1x, data.VD1y, data.VD1z);
            DirectionVector2 = new Vector3D(data.VD2x, data.VD2y, data.VD2z);
        }

        public Vector3D VectorPosition1 { get; }
        public Vector3D VectorPosition2 { get; }
        public Vector3D DirectionVector1 { get; }
        public Vector3D DirectionVector2 { get; }

        public bool OneWay => _data.OneWay;
        public byte Gate1ServerID => _data.Gate1ServerID;
        public byte Gate2ServerID => _data.Gate2ServerID;
        public string ParticleEffect1 => _data.ParticleEffect1;
        public string ParticleEffect2 => _data.ParticleEffect2;

        public double DetectionRadius1 => _data.DetectionRadius1;
        public double DetectionRadius2 => _data.DetectionRadius2;

        public string GateScript => _data.GateScript;

        public double GateSpawnDistance => _data.GateSpawnDistance;

        public GateData Serializable => _data;

        public GateData GetData()
        {
            return _data;
        }


    }
}
