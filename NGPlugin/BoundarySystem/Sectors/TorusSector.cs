using NexusAPI.ConfigAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using VRageMath;

namespace NGPlugin.BoundarySystem.Sectors
{
    public class TorusSector : SectorAPI
    {
        private readonly Vector3D direction;
        private readonly double majorRadius;
        private readonly double minorRadius;


        private BoundingSphereD outerSphere;
        private BoundingSphereD innerSphere;
        private List<BoundingSphereD> approximateSpheres;
        private Random random;

        public TorusSector(SectorData data) : base(data)
        {
            Center = new Vector3D(data.X, data.Y, data.Z);
            direction = new Vector3D(data.DX, data.DY, data.DZ).Normalized();
            majorRadius = data.RadiusKM * 1000;
            minorRadius = data.RingRadiusKM * 1000;

            outerSphere = new BoundingSphereD(Center, majorRadius + minorRadius);
            innerSphere = new BoundingSphereD(Center, majorRadius - minorRadius);
            approximateSpheres = GetApproximateSpheres().ToList();
            random = new Random(Guid.NewGuid().GetHashCode());
        }

        private Vector3D GetVectorFromRingCenter(Vector3D position)
        {
            // Project the position onto the plane formed by the direction vector
            Vector3D fromCenter = position - Center;
            Vector3D projectedPosition = fromCenter - direction * Vector3D.Dot(fromCenter, direction);

            // Use the direction on the plane to calculate the closest ring center
            Vector3D ringCenter = Center + (projectedPosition.Normalized() * majorRadius);

            return position - ringCenter;
        }

        public override double ClosestSurfaceDistance(Vector3D position)
        {
            double distFromRingCenter = GetVectorFromRingCenter(position).Length();
            return Math.Abs(distFromRingCenter - minorRadius);
        }

        public override Vector3D GetSurfaceDirection(Vector3D position, out double distance)
        {
            Vector3D fromCenter = GetVectorFromRingCenter(position);
            double distFromRingCenter = fromCenter.Length();
            if(distFromRingCenter > minorRadius)
            {
                distance = distFromRingCenter - minorRadius;
                return fromCenter / -distFromRingCenter;
            }

            distance = minorRadius - distFromRingCenter;
            return fromCenter / distFromRingCenter;
        }

        public override BoundingSphereD GetMaxBoundingSphereInside()
        {
            int randomIndex = random.Next(approximateSpheres.Count);
            return approximateSpheres[randomIndex];
        }

        public override bool Contains(Vector3D position)
        {
            //Simple check if inside the two spheres
            double centerDistance = Vector3D.Distance(position, Center);
            if (centerDistance > (majorRadius + minorRadius) || centerDistance < majorRadius - minorRadius)
                return false;

            // Distance from ring center must be less than the ring radius
            double ringDist2 = GetVectorFromRingCenter(position).LengthSquared();
            return ringDist2 < (minorRadius * minorRadius);
        }

        private IEnumerable<BoundingSphereD> GetApproximateSpheres()
        {
            Vector3D torusDirection = (direction - Center);
            torusDirection.Normalize();

            //Gets the perpendicular vector from direction
            torusDirection.CalculatePerpendicularVector(out Vector3D perpendicular);

            double arcLength = minorRadius;
            double step = majorRadius / arcLength;
            for (double i = 0; i < Math.PI * 2; i += step)
            {
                Vector3D stepDir = perpendicular.Rotate(torusDirection, step);
                Vector3D sphereCenter = (stepDir * majorRadius) + Center;
                yield return new BoundingSphereD(sphereCenter, minorRadius);
            }
        }

        public override ContainmentType Contains(SectorAPI other)
        {
            ContainmentType outerResult = other.IsInside(outerSphere);
            if (outerResult == ContainmentType.Disjoint)
                return outerResult; // Other sector is entirely outside the torus

            if(other is SphereSector sphere)
            {
                double ringDist2 = GetVectorFromRingCenter(sphere.Center).LengthSquared();
                double intersectionDist = minorRadius + sphere.Size;
                if (ringDist2 < intersectionDist * intersectionDist)
                    return ContainmentType.Intersects;
                return ContainmentType.Disjoint;
            }

            foreach (BoundingSphereD step in approximateSpheres)
            {
                if (other.IsInside(step) != ContainmentType.Disjoint)
                    return ContainmentType.Intersects; // Other sector is intersecting or inside the torus
            }

            return ContainmentType.Disjoint;
        }

        public override ContainmentType IsInside(BoundingSphereD sphere)
        {
            ContainmentType outerResult = sphere.Contains(outerSphere);
            if (outerResult != ContainmentType.Intersects)
                return outerResult; // This torus is entirely outside or inside the sphere

            // Torus is close to the edge of the sphere
            foreach (BoundingSphereD step in approximateSpheres)
            {
                if (sphere.Contains(step) != ContainmentType.Contains)
                    return ContainmentType.Intersects; // Part of the torus is outside the sphere
            }

            // All of the torus is inside the sphere
            return ContainmentType.Contains;
        }

        public override ContainmentType IsInside(BoundingBoxD box)
        {
            ContainmentType outerResult = box.Contains(outerSphere);
            if (outerResult != ContainmentType.Intersects)
                return outerResult; // This torus is entirely outside or inside the box

            // Torus is close to the edge of the sphere
            foreach (BoundingSphereD step in approximateSpheres)
            {
                if (box.Contains(step) != ContainmentType.Contains)
                    return ContainmentType.Intersects; // Part of the torus is outside the sphere
            }

            // All of the torus is inside the sphere
            return ContainmentType.Contains;
        }


        public override string ToString()
        {
            double radius = Math.Round(majorRadius / 1000, 2);
            double ringRadius = Math.Round(this.minorRadius / 1000, 2);
            return $"{SectorName ?? "null"} [{SectorShape}] Radius: {radius}km, Ring Radius: {ringRadius}km";
        }

        public override string GetSizeInfo()
        {
            double radius = Math.Round(majorRadius / 1000, 2);
            double ringRadius = Math.Round(this.minorRadius / 1000, 2);
            return $"Radius: {radius}km, Ring Radius: {ringRadius}km";
        }
    }
}
