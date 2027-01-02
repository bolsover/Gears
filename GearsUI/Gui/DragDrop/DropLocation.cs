using System;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.DragDrop
{
    /// <summary>World placement for a floating part and optional line-of-centres angle for a connected drop.</summary>
    public sealed class DropLocation
    {
        public DropLocation(Placement3D floatingPlacement = null, double? centreLineAngleDeg = null)
        {
            if (centreLineAngleDeg.HasValue &&
                (double.IsNaN(centreLineAngleDeg.Value) || double.IsInfinity(centreLineAngleDeg.Value)))
            {
                throw new ArgumentOutOfRangeException(nameof(centreLineAngleDeg), "The line-of-centres angle must be finite.");
            }

            FloatingPlacement = floatingPlacement;
            CentreLineAngleDeg = centreLineAngleDeg;
        }

        public Placement3D FloatingPlacement { get; }
        public double? CentreLineAngleDeg { get; }

        public static DropLocation FromRay(
            Vector3D rayOrigin,
            Vector3D rayDirection,
            Vector3D fallbackPlaneOrigin,
            Vector3D fallbackPlaneNormal,
            Placement3D targetPlacement = null)
        {
            var direction = rayDirection.Normalized();
            if (targetPlacement != null)
            {
                var planeNormal = targetPlacement.ZAxis;
                var denominator = direction.Dot(planeNormal);
                Vector3D point;
                if (Math.Abs(denominator) < 1e-8)
                {
                    var closestPoint = rayOrigin + direction * (targetPlacement.Origin - rayOrigin).Dot(direction);
                    point = closestPoint - planeNormal * (closestPoint - targetPlacement.Origin).Dot(planeNormal);
                }
                else
                {
                    var distance = (targetPlacement.Origin - rayOrigin).Dot(planeNormal) / denominator;
                    var intersection = rayOrigin + direction * distance;
                    point = intersection - planeNormal * (intersection - targetPlacement.Origin).Dot(planeNormal);
                }

                var offset = point - targetPlacement.Origin;
                var angle = Math.Atan2(offset.Dot(targetPlacement.YAxis), offset.Dot(targetPlacement.XAxis)) * 180.0 / Math.PI;
                return new DropLocation(centreLineAngleDeg: angle);
            }

            var origin = Vector3D.Zero;
            var normal = Vector3D.UnitZ;
            if (!TryIntersectPlane(rayOrigin, direction, origin, normal, out var floatingOrigin))
            {
                normal = fallbackPlaneNormal.Normalized();
                if (!TryIntersectPlane(rayOrigin, direction, fallbackPlaneOrigin, normal, out floatingOrigin))
                {
                    throw new InvalidOperationException("The drop ray does not intersect the floating placement plane.");
                }
            }

            return new DropLocation(new Placement3D(floatingOrigin));
        }

        private static bool TryIntersectPlane(
            Vector3D rayOrigin,
            Vector3D rayDirection,
            Vector3D planeOrigin,
            Vector3D planeNormal,
            out Vector3D intersection)
        {
            var denominator = rayDirection.Dot(planeNormal);
            if (Math.Abs(denominator) < 1e-8)
            {
                intersection = Vector3D.Zero;
                return false;
            }

            var distance = (planeOrigin - rayOrigin).Dot(planeNormal) / denominator;
            if (distance < 0.0)
            {
                intersection = Vector3D.Zero;
                return false;
            }

            intersection = rayOrigin + rayDirection * distance;
            return true;
        }
    }
}
