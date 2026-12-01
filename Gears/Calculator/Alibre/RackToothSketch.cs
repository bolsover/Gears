using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// The plan for exporting a rack to Alibre: the closed sketch of a single tooth cell (one pitch wide, with the tooth in the middle
    /// and the rack body below it), how the tooth is formed (an extrusion, or for a helical rack a rigid sweep along a slanted path
    /// that shears the section) and the linear pattern along the rack. The sketch is the end-face (transverse) section on the XY plane:
    /// the rack length runs along X and the tooth tips point towards +Y. The cell spans X = 0 to the pitch, so the patterned rack runs
    /// from X = 0 and starts and ends in the middle of a tooth space, like <see cref="RackComponent.BuildOutline"/>.
    /// All lengths are in Alibre units (centimetres).
    /// </summary>
    public sealed class RackToothSketch
    {
        public RackToothSketch(int teeth, double pitch, double extrusionDepth, string partName, IReadOnlyList<ToothSketchFigure> figures,
            double helixAngleDeg = 0.0, bool rightHand = true, double shearPerDepth = 0.0, bool isHerringbone = false)
        {
            Teeth = teeth;
            Pitch = pitch;
            ExtrusionDepth = extrusionDepth;
            PartName = partName;
            Figures = figures;
            HelixAngleDeg = helixAngleDeg;
            RightHand = rightHand;
            ShearPerDepth = shearPerDepth;
            IsHerringbone = isHerringbone && IsHelical;
        }

        /// <summary>Number of teeth, which is the number of instances of the linear pattern.</summary>
        public int Teeth { get; }

        /// <summary>Distance between pattern instances along X: the transverse pitch.</summary>
        public double Pitch { get; }

        /// <summary>Thickness of the rack (the face width) in centimetres.</summary>
        public double ExtrusionDepth { get; }

        public string PartName { get; }

        /// <summary>The figures of the closed tooth cell, in drawing order.</summary>
        public IReadOnlyList<ToothSketchFigure> Figures { get; }

        /// <summary>Helix angle in degrees; zero for a straight-toothed rack.</summary>
        public double HelixAngleDeg { get; }

        /// <summary>Hand of the rack teeth (a right-hand rack meshes with a left-hand pinion).</summary>
        public bool RightHand { get; }

        /// <summary>Sideways shift of the tooth section along X per unit of depth (Z); tan(beta) with the sign of the hand.</summary>
        public double ShearPerDepth { get; }

        public bool IsHelical => HelixAngleDeg > 1e-6;

        /// <summary>
        /// True for a herringbone rack: the tooth is swept over half the depth from the sketch plane and mirrored across it, so the part runs
        /// from -depth / 2 to +depth / 2. Only a helical rack can be herringbone.
        /// </summary>
        public bool IsHerringbone { get; }

        /// <summary>Depth over which the tooth is swept: the thickness of the rack, or half of it for a herringbone rack.</summary>
        public double SweepDepth => IsHerringbone ? ExtrusionDepth / 2.0 : ExtrusionDepth;

        /// <summary>Sideways shift (X, centimetres) of the far end of the swept tooth relative to the sketch plane.</summary>
        public double ShearTotal => ShearPerDepth * SweepDepth;

        /// <summary>True when the figures form one closed loop: every end point meets exactly one other end point.</summary>
        public bool IsClosed(double tolerance = 1e-6)
        {
            var ends = new List<double[]>();
            foreach (var figure in Figures)
            {
                ends.Add(new[] { figure.StartX, figure.StartY });
                ends.Add(new[] { figure.EndX, figure.EndY });
            }

            for (var i = 0; i < ends.Count; i++)
            {
                var matches = 0;
                for (var j = 0; j < ends.Count; j++)
                {
                    if (i == j) continue;
                    var dx = ends[i][0] - ends[j][0];
                    var dy = ends[i][1] - ends[j][1];
                    if (Math.Sqrt(dx * dx + dy * dy) <= tolerance) matches++;
                }

                if (matches != 1) return false;
            }

            return ends.Count > 0;
        }
    }
}
