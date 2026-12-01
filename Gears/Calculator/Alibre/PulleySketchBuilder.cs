using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>Builds the <see cref="PulleySketch"/> of a synchronous-belt pulley.</summary>
    public static class PulleySketchBuilder
    {
        private const int Decimals = 7;

        /// <summary>The part name, for example <c>HtdPulley_5M_Z20_B15</c>.</summary>
        public static string PartName(TimingPulleyComponent pulley)
        {
            if (pulley == null) throw new ArgumentNullException(nameof(pulley));
            return string.Format(CultureInfo.InvariantCulture, "{0}Pulley_{1}_Z{2}_B{3:0.##}", pulley.BeltProfile.PartPrefix,
                pulley.BeltProfile.Name, pulley.Teeth, pulley.FaceWidth);
        }

        public static string PartName(HtdPulleyComponent pulley) => PartName((TimingPulleyComponent)pulley);

        public static PulleySketch Build(TimingPulleyComponent pulley)
        {
            if (pulley == null) throw new ArgumentNullException(nameof(pulley));
            pulley.Validate();

            var profile = pulley.BeltProfile;
            var outsideRadius = pulley.OutsideDiameter / 2.0;
            var rootRadius = outsideRadius - profile.ToothHeight;
            var groove = profile.Groove;
            var half = groove.HalfPoints;
            var step = 2.0 * Math.PI / pulley.Teeth;
            var halfAngle = half[half.Count - 1].X / outsideRadius;
            if (step - 2.0 * halfAngle <= 1e-4)
            {
                throw new InvalidOperationException(
                    $"Pulley '{pulley.Id}': {pulley.Teeth} grooves are too few for the {profile.DisplayName} profile; the grooves would overlap.");
            }

            var edgeSectionIndex = -1;
            for (var i = 0; i < groove.HalfSections.Count; i++)
            {
                if (string.Equals(groove.HalfSections[i].Name, "Edge", StringComparison.Ordinal))
                {
                    edgeSectionIndex = i;
                    break;
                }
            }

            if (edgeSectionIndex < 0) throw new InvalidOperationException($"Profile '{profile.DisplayName}' has no edge section.");
            var edgeStart = 0;
            for (var i = 0; i < edgeSectionIndex; i++) edgeStart += groove.HalfSections[i].Points.Count - 1;
            var flankStart = edgeStart - 1;

            GearPoint Map(double sign, GearPoint p)
            {
                var radius = rootRadius + p.Y;
                var angle = sign * p.X / radius;
                return new GearPoint(Q(radius * Math.Cos(angle)), Q(radius * Math.Sin(angle)));
            }

            GearPoint OnOutside(double angle) => new GearPoint(Q(outsideRadius * Math.Cos(angle)), Q(outsideRadius * Math.Sin(angle)));

            var origin = new GearPoint(0.0, 0.0);
            var leftRim = OnOutside(-step / 2.0);
            var rightRim = OnOutside(step / 2.0);
            var leftEnd = Map(-1.0, half[half.Count - 1]);
            var rightEnd = Map(1.0, half[half.Count - 1]);

            var leftEdge = new List<GearPoint>();
            for (var i = half.Count - 1; i >= edgeStart; i--) leftEdge.Add(Map(-1.0, half[i]));

            var bottom = new List<GearPoint>();
            for (var i = flankStart; i >= 1; i--) bottom.Add(Map(-1.0, half[i]));
            for (var i = 0; i <= flankStart; i++) bottom.Add(Map(1.0, half[i]));

            var rightEdge = new List<GearPoint>();
            for (var i = edgeStart; i < half.Count; i++) rightEdge.Add(Map(1.0, half[i]));

            var figures = new List<ToothSketchFigure>
            {
                Line("RadialLeft", origin, leftRim),
                new ToothSketchFigure(ToothSketchFigureKind.Arc, "RimLeft", leftRim.X, leftRim.Y, leftEnd.X, leftEnd.Y),
                Spline("EdgeLeft", leftEdge),
                Line("FlankLeft", leftEdge[leftEdge.Count - 1], bottom[0]),
                Spline("Bottom", bottom),
                Line("FlankRight", bottom[bottom.Count - 1], rightEdge[0]),
                Spline("EdgeRight", rightEdge),
                new ToothSketchFigure(ToothSketchFigureKind.Arc, "RimRight", rightEnd.X, rightEnd.Y, rightRim.X, rightRim.Y),
                Line("RadialRight", rightRim, origin)
            };

            var references = new List<ToothSketchReferenceCircle>
            {
                new ToothSketchReferenceCircle("PitchDiameter", Q(pulley.PitchDiameter / 2.0))
            };
            var tooth = new SingleToothSketch(pulley.Teeth, Q(pulley.FaceWidth), PartName(pulley), figures, references);

            IReadOnlyList<ToothSketchFigure> flange = null;
            if (pulley.HasFlanges)
            {
                var halfWidth = pulley.FaceWidth / 2.0;
                flange = Rectangle(Q(pulley.FlangeDiameter / 2.0), Q(halfWidth), Q(halfWidth + pulley.FlangeThickness));
            }

            return new PulleySketch(tooth, flange);
        }

        public static PulleySketch Build(HtdPulleyComponent pulley) => Build((TimingPulleyComponent)pulley);

        private static IReadOnlyList<ToothSketchFigure> Rectangle(double radius, double z0, double z1)
        {
            var a = new GearPoint(0.0, z0);
            var b = new GearPoint(radius, z0);
            var c = new GearPoint(radius, z1);
            var d = new GearPoint(0.0, z1);
            return new List<ToothSketchFigure> { Line("FlangeBottom", a, b), Line("FlangeOuter", b, c), Line("FlangeTop", c, d), Line("FlangeAxis", d, a) };
        }

        private static ToothSketchFigure Line(string name, GearPoint from, GearPoint to)
        {
            return new ToothSketchFigure(ToothSketchFigureKind.Line, name, from.X, from.Y, to.X, to.Y);
        }

        private static ToothSketchFigure Spline(string name, List<GearPoint> points)
        {
            var first = points[0];
            var last = points[points.Count - 1];
            return new ToothSketchFigure(ToothSketchFigureKind.Spline, name, first.X, first.Y, last.X, last.Y, 0.0, 0.0, points);
        }

        /// <summary>Rounds a length in millimetres to 7 decimal places and converts it to Alibre units.</summary>
        private static double Q(double millimetres)
        {
            return Math.Round(millimetres, Decimals) * SingleToothSketchBuilder.MmToAlibreUnits;
        }
    }
}
