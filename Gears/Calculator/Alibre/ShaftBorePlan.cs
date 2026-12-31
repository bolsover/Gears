using System;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// The circular through cut that gives an exported gear or pulley a bore matching the shaft it is mounted on: the radius of the circle
    /// and the total mid-plane depth of the cut, both in Alibre sketch units (1 mm is 0.1). Pure geometry, so it is testable without Alibre.
    /// </summary>
    public sealed class ShaftBorePlan
    {
        /// <summary>Margin added to each end of the body so that the cut passes through it completely (mm).</summary>
        public const double EndMarginMm = 2.0;

        /// <summary>Dedendum of a standard involute gear in modules, used to estimate the root circle (conservative: ignores profile shift).</summary>
        private const double DedendumInModules = 1.25;

        private ShaftBorePlan(double diameterMm, double radius, double depth)
        {
            DiameterMm = diameterMm;
            Radius = radius;
            Depth = depth;
        }

        /// <summary>Bore diameter (mm).</summary>
        public double DiameterMm { get; }

        /// <summary>Radius of the circle in sketch units.</summary>
        public double Radius { get; }

        /// <summary>Total depth of the mid-plane cut in sketch units: more than the whole body, including a hub or flange.</summary>
        public double Depth { get; }

        /// <summary>
        /// The bore of a gear or pulley, or null when there is nothing to cut: no positive bore or shaft diameter, an internal gear, a
        /// component that is not an involute gear or timing pulley, or a bore that is not smaller than the root circle.
        /// </summary>
        public static ShaftBorePlan For(GearComponent component)
        {
            if (component == null) throw new ArgumentNullException(nameof(component));

            double diameter;
            double rootDiameter;
            switch (component)
            {
                case InvoluteGearComponent gear:
                    if (gear.IsInternal) return null;
                    diameter = ShaftDiameter(gear);
                    rootDiameter = gear.PitchDiameter - 2.0 * DedendumInModules * gear.Module;
                    break;
                case TimingPulleyComponent pulley:
                    diameter = pulley.BoreDiameter > 0.0 ? pulley.BoreDiameter : ShaftDiameter(pulley);
                    rootDiameter = pulley.RootDiameter;
                    break;
                default:
                    return null;
            }

            if (!(diameter > 0.0) || !(diameter < rootDiameter)) return null;

            component.GetBodyAxialExtent(out var start, out var end);
            // A gear is extruded from the sketch plane, a pulley about it, so cover the face width on either side of the plane.
            var halfLength = Math.Max(Math.Max(Math.Abs(start), Math.Abs(end)), component.FaceWidth);
            var depthMm = 2.0 * (halfLength + EndMarginMm);

            return new ShaftBorePlan(diameter, Q(diameter / 2.0), Q(depthMm));
        }

        private static double ShaftDiameter(GearComponent component)
            => component.CarrierShaft != null ? component.CarrierShaft.Diameter : 0.0;

        private static double Q(double millimetres)
            => Math.Round(millimetres, 7) * SingleToothSketchBuilder.MmToAlibreUnits;
    }
}
