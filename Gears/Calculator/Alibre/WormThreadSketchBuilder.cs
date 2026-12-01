using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>
    /// Builds the <see cref="WormThreadSketch"/> of a <see cref="WormComponent"/>, and names the Alibre part of a worm wheel.
    /// Lengths are rounded to 7 decimal places in millimetres and then converted to Alibre units (centimetres).
    /// </summary>
    public static class WormThreadSketchBuilder
    {
        private const int Decimals = 7;

        /// <summary>Points on each spiral flank.</summary>
        private const int FlankPoints = 16;

        /// <summary>Throws <see cref="InvalidOperationException"/> when the worm cannot be exported.</summary>
        public static WormThreadSketch Build(WormComponent worm)
        {
            if (worm == null) throw new ArgumentNullException(nameof(worm));
            worm.Validate();

            var pitch = worm.AxialPitch;
            var tanAlpha = Math.Tan(worm.AxialPressureAngleRad);

            // Half widths (along the axis) of the thread at the tip and at the root.
            var halfTip = pitch / 4.0 - worm.Module * tanAlpha;
            var halfRoot = Math.Min(pitch / 4.0 + (worm.Module + worm.Clearance) * tanAlpha, pitch / 2.0);
            if (halfTip <= 0)
            {
                throw new InvalidOperationException($"Worm '{worm.Id}': the pressure angle is too large for the thread tip to have a flat top.");
            }

            var starts = worm.Starts;
            var lead = worm.Lead;
            var hand = worm.IsRightHand ? 1.0 : -1.0;
            var turnPerMm = 2.0 * Math.PI / lead;

            // The section is taken at the end of the part (Z = 0 here, Z = -L/2 in the component). w is the axial distance from the
            // thread centre, and the angle grows with w: theta = thetaCentre + turnPerMm * w.
            var z0 = -worm.FaceWidth / 2.0;
            var thetaCentre = hand * turnPerMm * z0;

            GearPoint At(double w)
            {
                var theta = thetaCentre + turnPerMm * w;
                var r = worm.RadiusAt(theta, z0);
                return new GearPoint(Q(r * Math.Cos(theta)), Q(r * Math.Sin(theta)));
            }

            var half = pitch / 2.0;
            var b0 = At(-half);
            var b1 = At(-halfRoot);
            var b2 = At(-halfTip);
            var b3 = At(halfTip);
            var b4 = At(halfRoot);
            var b5 = At(half);

            var rootArcs = halfRoot < half - 1e-9;
            if (!rootArcs)
            {
                b1 = b0;
                b4 = b5;
            }

            // A single start goes all the way round: the end of the section is its start.
            if (starts == 1)
            {
                if (rootArcs) b5 = b0;
                else
                {
                    b4 = b0;
                    b5 = b0;
                }
            }

            var figures = new List<ToothSketchFigure>();

            if (starts > 1)
            {
                figures.Add(new ToothSketchFigure(ToothSketchFigureKind.Line, "Radial line 1", 0.0, 0.0, b0.X, b0.Y));
            }

            if (rootArcs) figures.Add(Arc("Root arc 1", b0, b1));
            figures.Add(Flank("Flank 1", b1, b2, At, -halfRoot, -halfTip));
            figures.Add(Arc("Tip arc", b2, b3));
            figures.Add(Flank("Flank 2", b3, b4, At, halfTip, halfRoot));
            if (rootArcs) figures.Add(Arc("Root arc 2", b4, b5));

            if (starts > 1)
            {
                figures.Add(new ToothSketchFigure(ToothSketchFigureKind.Line, "Radial line 2", b5.X, b5.Y, 0.0, 0.0));
            }

            var circles = new List<ToothSketchReferenceCircle>
            {
                new ToothSketchReferenceCircle("Root circle", Q(worm.RootRadius)),
                new ToothSketchReferenceCircle("Pitch circle", Q(worm.PitchRadius)),
                new ToothSketchReferenceCircle("Tip circle", Q(worm.TipRadius))
            };

            var length = Q(worm.FaceWidth);
            var helix = new SingleToothHelix(worm.LeadAngleDeg, worm.IsRightHand, length, Q(lead), Q(worm.PitchRadius));
            return new WormThreadSketch(PartName(worm), length, figures, circles, starts, helix);
        }

        /// <summary>The name of the Alibre part, for example <c>Worm_S2_M2_Q10_R</c>.</summary>
        public static string PartName(WormComponent worm)
        {
            return $"Worm_S{worm.Starts}_M{FormatNumber(worm.Module)}_Q{FormatNumber(worm.DiameterQuotient)}_{worm.HelicalDirection}";
        }

        /// <summary>The name of the Alibre part of a worm wheel, for example <c>WormWheel_Z30_M2_L5p71R</c> (L is the lead angle).</summary>
        public static string PartName(WormWheelComponent wheel)
        {
            return $"WormWheel_Z{wheel.Teeth}_M{FormatNumber(wheel.Module)}_L{FormatNumber(wheel.LeadAngleDeg)}{wheel.HelicalDirection}";
        }

        /// <summary>An arc about the Z axis, drawn anticlockwise from <paramref name="from"/> to <paramref name="to"/>.</summary>
        private static ToothSketchFigure Arc(string name, GearPoint from, GearPoint to)
        {
            return new ToothSketchFigure(ToothSketchFigureKind.Arc, name, from.X, from.Y, to.X, to.Y);
        }

        /// <summary>A spiral flank: a spline through points between w1 and w2 that starts and ends exactly on the given points.</summary>
        private static ToothSketchFigure Flank(string name, GearPoint from, GearPoint to, Func<double, GearPoint> at, double w1, double w2)
        {
            var points = new List<GearPoint>(FlankPoints) { from };
            for (var i = 1; i < FlankPoints - 1; i++)
            {
                points.Add(at(w1 + (w2 - w1) * i / (FlankPoints - 1)));
            }

            points.Add(to);
            return new ToothSketchFigure(ToothSketchFigureKind.Spline, name, from.X, from.Y, to.X, to.Y, 0.0, 0.0, points);
        }

        private static string FormatNumber(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture).Replace('.', 'p');
        }

        private static double Q(double millimetres)
        {
            return Math.Round(millimetres, Decimals) * SingleToothSketchBuilder.MmToAlibreUnits;
        }
    }
}
