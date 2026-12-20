using NexusAPI.ConfigAPI;
using NGPlugin.Config;
using System.Collections.Generic;
using System.Linq;
using VRageMath;

namespace NGPlugin.BoundarySystem.Sectors
{
    public abstract class SectorAPI
    {
        public ushort SectorID { get; }

        public Vector3D Center { get; protected set; }

        public string SectorName { get; }

        public byte OnServerID { get; }

        public string SectorBoundaryScript { get; }

        public SectorShapeEnum SectorShape { get; }

        public ServerAPI ParentServer { get; set; }

        public string SectorDescription { get; }

        public int ContainsCount { get; private set; }

        private SectorData _data { get; }

        public SectorAPI(SectorData data)
        {
            SectorID = data.SectorID;
            SectorName = data.SectorName;
            OnServerID = data.OnServerID;
            SectorBoundaryScript = data.SectorBoundaryScript;
            SectorShape = data.SectorShape;
            SectorDescription = data.SectorDescription;
            _data = data;
        }

        public SectorAPI(SectorShapeEnum shape)
        {
            SectorID = 0;
            SectorName = "Dummy Sector";
            SectorShape = shape;
        }


        public int ComputeLevel(IEnumerable<SectorAPI> allSectors)
        {
            ContainsCount = allSectors.Count(x => x.SectorID != SectorID && Contains(x) == ContainmentType.Contains);
            return ContainsCount;
        }

        public void MakeGeneralSector()
        {
            ContainsCount = int.MaxValue;
        }

        public abstract bool Contains(Vector3D position);

        public abstract BoundingSphereD GetMaxBoundingSphereInside();

        public abstract Vector3D GetSurfaceDirection(Vector3D position, out double distance);

        public abstract double ClosestSurfaceDistance(Vector3D position);

        public abstract ContainmentType Contains(SectorAPI other);
        public abstract ContainmentType IsInside(BoundingSphereD sphere);
        public abstract ContainmentType IsInside(BoundingBoxD box);

        public override string ToString()
        {
            return $"{SectorName ?? "null"} [{SectorShape}]";
        }

        public abstract string GetSizeInfo();

        public SectorData GetData()
        {
            return _data;
        }
    }
}
