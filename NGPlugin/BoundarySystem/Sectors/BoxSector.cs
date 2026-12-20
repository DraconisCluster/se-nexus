using NexusAPI.ConfigAPI;
using System;
using VRageMath;

namespace NGPlugin.BoundarySystem.Sectors
{
    public class BoxSector : SectorAPI
    {
        public BoundingBoxD BoundingBox { get; }

        private Vector3D min;
        private Vector3D max;

        public BoxSector(SectorData data) : base(data)
        {
            Vector3D min = new Vector3D(data.X, data.Y, data.Z);
            Vector3D max = new Vector3D(data.DX, data.DY, data.DZ);
            this.min = Vector3D.Min(min, max);
            this.max = Vector3D.Max(min, max);

            BoundingBox = new BoundingBoxD(this.min, this.max);
            Center = BoundingBox.Center;
        }

        public override double ClosestSurfaceDistance(Vector3D position)
        {
            if(BoundingBox.Contains(position) != ContainmentType.Contains)
            {
                Vector3D surfacePoint = Vector3D.Clamp(position, min, max);
                return Math.Abs(Vector3D.Distance(position, surfacePoint));
            }

            Vector3D perAxisMin = Vector3D.Min(Vector3D.Abs(position - min), Vector3D.Abs(max - position));
            return perAxisMin.Min();
        }

        public override Vector3D GetSurfaceDirection(Vector3D position, out double distance)
        {
            BoundingBoxD box = BoundingBox;

            if (box.Contains(position) != ContainmentType.Contains)
            {
                Vector3D surfacePoint = Vector3D.Clamp(position, box.Min, box.Max);
                Vector3D positionToSurface = surfacePoint - position;
                distance = positionToSurface.Length();
                return positionToSurface / distance;
            }

            int x = GetSurfaceDirection(position.X, min.X, max.X, out double distanceX);
            int y = GetSurfaceDirection(position.Y, min.Y, max.Y, out double distanceY);
            int z = GetSurfaceDirection(position.Z, min.Z, max.Z, out double distanceZ);
            if(distanceX < distanceY)
            {
                if(distanceX < distanceZ)
                {
                    distance = distanceX;
                    return new Vector3D(x, 0, 0);
                }
                else
                {
                    distance = distanceZ;
                    return new Vector3D(0, 0, z);
                }
            }
            else
            {
                if (distanceY < distanceZ)
                {
                    distance = distanceY;
                    return new Vector3D(0, y, 0);
                }
                else
                {
                    distance = distanceZ;
                    return new Vector3D(0, 0, z);
                }
            }

        }
        
        private int GetSurfaceDirection(double position, double min, double max, out double distance)
        {
            double minDist = position - min;
            double maxDist = max - position;
            if (minDist < maxDist)
            {
                distance = minDist;
                return -1;
            }

            distance = maxDist;
            return 1;
        }

        public override bool Contains(Vector3D position)
        {
            ContainmentType type = BoundingBox.Contains(position);
            return type == ContainmentType.Contains;
        }

        public override BoundingSphereD GetMaxBoundingSphereInside()
        {
            return new BoundingSphereD(Center, BoundingBox.HalfExtents.Min());
        }

        public override ContainmentType Contains(SectorAPI other)
        {
            return other.IsInside(BoundingBox);
        }

        public override ContainmentType IsInside(BoundingSphereD sphere)
        {
            return sphere.Contains(BoundingBox);
        }

        public override ContainmentType IsInside(BoundingBoxD box)
        {
            return box.Contains(BoundingBox);
        }

        public override string ToString()
        {
            Vector3D size = Vector3D.Round(BoundingBox.Extents / 1000, 2);
            return $"{SectorName ?? "null"} [{SectorShape}] Size: {size.X}x{size.Y}x{size.Z}km";
        }

        public override string GetSizeInfo()
        {
            Vector3D size = Vector3D.Round(BoundingBox.Extents / 1000, 2);
            return $"Size: {size.X}x{size.Y}x{size.Z}km";
        }
    }
}
