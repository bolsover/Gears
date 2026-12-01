using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// The plan for exporting a worm to Alibre. A worm is made the way a helical gear is made:
    /// 1. the end-face (transverse) section of ONE thread start is sketched on the XY plane as a closed wedge. The section of a worm
    ///    repeats every 360 / starts degrees, so the wedge is one start wide and is closed by two radial lines to the axis (a
    ///    single-start worm has a section that goes all the way round, which closes on itself without radial lines);
    /// 2. the wedge is swept along a helix about the Z axis with a helical boss (height = threaded length, pitch = lead), which turns
    ///    it through 2 pi per lead, so the single thread is formed;
    /// 3. for a worm with several starts the thread is circular-patterned about the Z axis, one instance per start.
    /// The wedge is built from the same radius function as the 3D model (<see cref="WormComponent.RadiusAt"/>), at the start of the
    /// part: the root arc, the spiral flank, the tip arc, the other flank and the root arc again. The part runs from Z = 0 to the
    /// threaded length. At Z = 0 the thread centre is at the angle it has in <see cref="WormComponent"/> at its end face
    /// (Z = -L/2), so the thread positions agree with the 3D model. All lengths are in Alibre units (centimetres).
    /// </summary>
    public sealed class WormThreadSketch
    {
        public WormThreadSketch(string partName, double length, IReadOnlyList<ToothSketchFigure> figures,
            IReadOnlyList<ToothSketchReferenceCircle> referenceCircles, int starts, SingleToothHelix helix)
        {
            PartName = partName;
            Length = length;
            Figures = figures;
            ReferenceCircles = referenceCircles;
            Starts = starts;
            Helix = helix;
        }

        public string PartName { get; }

        /// <summary>Length of the worm along Z, from Z = 0: the threaded length.</summary>
        public double Length { get; }

        /// <summary>The figures of the closed one-start section on the XY plane, in drawing order.</summary>
        public IReadOnlyList<ToothSketchFigure> Figures { get; }

        /// <summary>Reference circles (root, pitch and tip) drawn in the sketch to document the diameters.</summary>
        public IReadOnlyList<ToothSketchReferenceCircle> ReferenceCircles { get; }

        /// <summary>Number of thread starts; the thread is circular-patterned this many times.</summary>
        public int Starts { get; }

        /// <summary>The helix the section is swept along: height, lead (axial advance per turn), hand.</summary>
        public SingleToothHelix Helix { get; }

        /// <summary>Angle between the thread instances, in radians.</summary>
        public double PatternAngle => 2.0 * Math.PI / Starts;

        /// <summary>True when the figures form one closed loop.</summary>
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
