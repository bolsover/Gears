using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>
    /// The plan for exporting one involute gear to Alibre: the closed sketch of a single tooth, how the tooth is formed (extrusion,
    /// or a helical boss for a helical gear) and the circular pattern. The sketch is a wedge one pitch wide. For an external gear it
    /// is the tooth profile closed by two radial lines to the gear axis. For an internal gear it is the inner tooth profile closed by
    /// two radial lines out to the rim and a rim arc. Either way the patterned copies tile into a solid gear. All lengths are in
    /// Alibre units (centimetres).
    /// </summary>
    public sealed class SingleToothSketch
    {
        public SingleToothSketch(int teeth, double extrusionDepth, string partName, IReadOnlyList<ToothSketchFigure> figures,
            IReadOnlyList<ToothSketchReferenceCircle> referenceCircles, bool isInternal = false, SingleToothHelix helix = null, bool isHerringbone = false)
        {
            Teeth = teeth;
            ExtrusionDepth = extrusionDepth;
            PartName = partName;
            Figures = figures;
            ReferenceCircles = referenceCircles;
            IsInternal = isInternal;
            Helix = helix;
            IsHerringbone = isHerringbone && helix != null;
        }

        /// <summary>
        /// True for a herringbone gear: the tooth is swept along the helix over half the face width, starting at the sketch plane, and then
        /// mirrored across the sketch plane, so the part runs from -FaceWidth / 2 to +FaceWidth / 2. Only a helical gear can be herringbone.
        /// </summary>
        public bool IsHerringbone { get; }

        /// <summary>True for an internal (ring) gear.</summary>
        public bool IsInternal { get; }

        /// <summary>The helix the tooth is swept along; null for a spur gear, which is extruded straight.</summary>
        public SingleToothHelix Helix { get; }

        public bool IsHelical => Helix != null;

        public int Teeth { get; }

        /// <summary>Angle between pattern instances, in radians.</summary>
        public double PatternAngle => 2.0 * Math.PI / Teeth;

        /// <summary>Thickness of the extruded tooth (the face width) in centimetres.</summary>
        public double ExtrusionDepth { get; }

        public string PartName { get; }

        /// <summary>The figures of the closed profile, in drawing order.</summary>
        public IReadOnlyList<ToothSketchFigure> Figures { get; }

        public IReadOnlyList<ToothSketchReferenceCircle> ReferenceCircles { get; }

        /// <summary>
        /// True when the figures form closed loops: every figure end point meets exactly one other end point within
        /// <paramref name="tolerance"/> (centimetres).
        /// </summary>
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
