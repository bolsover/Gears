using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>
    /// Builds the <see cref="RackToothSketch"/> of a straight or helical rack. Lengths are rounded to 7 decimal places in millimetres
    /// and then converted to Alibre units (centimetres), as for the gear sketches.
    /// </summary>
    public static class RackToothSketchBuilder
    {
        private const int Decimals = 7;

        /// <summary>Two sketch points closer than this (centimetres) are the same point.</summary>
        private const double SamePoint = 1e-9;

        /// <summary>Throws <see cref="InvalidOperationException"/> when the rack cannot be exported.</summary>
        public static RackToothSketch Build(RackComponent rack)
        {
            if (rack == null) throw new ArgumentNullException(nameof(rack));
            rack.Validate();

            var pitch = rack.Pitch;
            var tanAlpha = Math.Tan(rack.TransversePressureAngleRad);
            var addendum = rack.Module;
            var dedendum = rack.Module + rack.Clearance;
            var thickness = pitch / 2.0 - rack.Backlash / 2.0;

            var halfTip = thickness / 2.0 - addendum * tanAlpha;
            var halfRoot = Math.Min(thickness / 2.0 + dedendum * tanAlpha, pitch / 2.0);
            if (halfTip <= 0)
            {
                throw new InvalidOperationException($"Rack '{rack.Id}': the pressure angle is too large for the tooth tip to have a flat top.");
            }

            var centre = pitch / 2.0;
            var bottom = -dedendum - rack.BodyHeight;

            var millimetres = new[]
            {
                new[] { 0.0, bottom },
                new[] { pitch, bottom },
                new[] { pitch, -dedendum },
                new[] { centre + halfRoot, -dedendum },
                new[] { centre + halfTip, addendum },
                new[] { centre - halfTip, addendum },
                new[] { centre - halfRoot, -dedendum },
                new[] { 0.0, -dedendum }
            };

            var points = new List<double[]>();
            foreach (var point in millimetres)
            {
                var scaled = new[] { Q(point[0]), Q(point[1]) };
                if (points.Count > 0 && Same(points[points.Count - 1], scaled)) continue;
                points.Add(scaled);
            }

            if (points.Count > 1 && Same(points[0], points[points.Count - 1])) points.RemoveAt(points.Count - 1);

            var figures = new List<ToothSketchFigure>();
            for (var i = 0; i < points.Count; i++)
            {
                var from = points[i];
                var to = points[(i + 1) % points.Count];
                figures.Add(new ToothSketchFigure(ToothSketchFigureKind.Line, "Line " + (i + 1), from[0], from[1], to[0], to[1]));
            }

            var depth = Q(rack.FaceWidth);
            return new RackToothSketch(rack.Teeth, Q(pitch), depth, PartName(rack), figures,
                rack.IsHelical ? rack.HelixAngleDeg : 0.0, rack.HelicalDirection == "R", rack.ShearPerZ, rack.IsHerringbone);
        }

        /// <summary>
        /// The name of the Alibre part, for example <c>Rack_Z12_M2</c>, <c>HelicalRack_Z12_M2_B15R</c> or <c>HerringboneRack_Z12_M2_B15R</c>.
        /// </summary>
        public static string PartName(RackComponent rack)
        {
            var kind = rack.IsHelical ? (rack.IsHerringbone ? "HerringboneRack" : "HelicalRack") : "Rack";
            var name = $"{kind}_Z{rack.Teeth}_M{FormatNumber(rack.Module)}";
            if (rack.IsHelical) name += $"_B{FormatNumber(rack.HelixAngleDeg)}{rack.HelicalDirection}";
            return name;
        }

        private static string FormatNumber(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', 'p');
        }

        private static double Q(double millimetres)
        {
            return Math.Round(millimetres, Decimals) * SingleToothSketchBuilder.MmToAlibreUnits;
        }

        private static bool Same(double[] a, double[] b)
        {
            return Math.Abs(a[0] - b[0]) < SamePoint && Math.Abs(a[1] - b[1]) < SamePoint;
        }
    }
}
