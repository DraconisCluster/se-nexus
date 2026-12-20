using NexusAPI.ConfigAPI;
using NLog;
using System;
using VRageMath;

namespace NGPlugin.BoundarySystem.Sectors
{
    public class SphereSector : SectorAPI
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public double Size { get; set; }
        private BoundingSphereD BoundingSphere { get; }

        public SphereSector(SectorData data) : base(data)
        {
            Center = new Vector3D(data.X, data.Y, data.Z);
            Size = data.RadiusKM * 1000;
            BoundingSphere = new BoundingSphereD(Center, Size);
        }

        public SphereSector(Vector3D pos, double radius_meters) : base(SectorShapeEnum.Sphere) 
        {
            Size = radius_meters;
            Center = pos;
            BoundingSphere = new BoundingSphereD(Center, Size);
        }


        public override bool Contains(Vector3D position)
        {
            ContainmentType type = BoundingSphere.Contains(position);
            return type == ContainmentType.Contains;
        }

        public override double ClosestSurfaceDistance(Vector3D position)
        {
            double radius = BoundingSphere.Radius;
            if (radius <= 0)
                return double.PositiveInfinity;
            return Math.Abs(Vector3D.Distance(BoundingSphere.Center, position) - radius);
        }

        public override Vector3D GetSurfaceDirection(Vector3D position, out double distance)
        {
            BoundingSphereD sphere = BoundingSphere;

            double radius = sphere.Radius;
            if(radius <= 0)
            {
                distance = double.PositiveInfinity;
                return Vector3D.Zero;
            }

            Vector3D fromCenter = position - sphere.Center;
            double fromCenterDistance = fromCenter.Length();
            if(fromCenterDistance > radius)
            {
                distance = fromCenterDistance - radius;
                return fromCenter / -fromCenterDistance;
            }

            distance = radius - fromCenterDistance;
            return fromCenter / fromCenterDistance;
        }

        public override BoundingSphereD GetMaxBoundingSphereInside()
        {
            return BoundingSphere;
        }

        public override ContainmentType Contains(SectorAPI other)
        {
            
            return other.IsInside(BoundingSphere);
        }

        public override ContainmentType IsInside(BoundingSphereD sphere)
        {
            return sphere.Contains(BoundingSphere);
        }

        public override ContainmentType IsInside(BoundingBoxD box)
        {
            return box.Contains(BoundingSphere);
        }

        public override string ToString()
        {
            return $"{SectorName ?? "null"} [{SectorShape}] Radius: {RadiusFormat()}";
        }

        public string RadiusFormat()
        {
            double km = Math.Round(Size / 1000, 2);
            if (km >= 1_000_000_000)
                return $"{km / 1_000_000_000:0.##}B km";
            if (km >= 1_000_000)
                return $"{km / 1_000_000:0.##}M km";
            if (km >= 1_000)
                return $"{km / 1_000:0.##}K km";

            return $"{km:0.##} km";
        }

        public override string GetSizeInfo()
        {
            double radius = Math.Round(BoundingSphere.Radius, 2);
            return $"Radius: {radius}km";
        }
    }
}
