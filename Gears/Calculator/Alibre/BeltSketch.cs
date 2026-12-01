using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// The plan for exporting one timing belt to Alibre: a closed ring sketch on the XY plane, made of an outer and an inner loop. The
    /// outer loop (the back of the belt) is two straight runs and an arc round each pulley. The inner loop has the same path at the outside
    /// diameter of the pulleys with the HTD teeth on it (see <see cref="BeltToothPath"/>): each tooth is three splines and two lines, and
    /// the lands between the teeth are arcs or lines. It is extruded mid-plane to the belt width, so the
    /// XY plane is the mid-plane of the belt. The driver pulley's axis is the origin and the driven pulley lies at the centre distance
    /// along the line of centres, as in the 3D view. All lengths are in Alibre units (centimetres).
    /// </summary>
    public sealed class BeltSketch
    {
        public BeltSketch(string partName, double width, IReadOnlyList<ToothSketchFigure> outerLoop, IReadOnlyList<ToothSketchFigure> innerLoop)
        {
            PartName = partName;
            Width = width;
            OuterLoop = outerLoop ?? throw new ArgumentNullException(nameof(outerLoop));
            InnerLoop = innerLoop ?? throw new ArgumentNullException(nameof(innerLoop));
        }

        public string PartName { get; }

        /// <summary>Width of the belt, which is the extrusion depth, in centimetres.</summary>
        public double Width { get; }

        /// <summary>The loop on the back of the belt (the larger one), anticlockwise.</summary>
        public IReadOnlyList<ToothSketchFigure> OuterLoop { get; }

        /// <summary>The loop on the pulley side of the belt (the smaller one), anticlockwise.</summary>
        public IReadOnlyList<ToothSketchFigure> InnerLoop { get; }

        /// <summary>Both loops, outer first, in drawing order.</summary>
        public IReadOnlyList<ToothSketchFigure> Figures
        {
            get
            {
                var all = new List<ToothSketchFigure>(OuterLoop);
                all.AddRange(InnerLoop);
                return all;
            }
        }

        /// <summary>True when each loop is closed on its own.</summary>
        public bool IsClosed(double tolerance = 1e-6)
        {
            return new SingleToothSketch(1, Width, PartName, OuterLoop, null).IsClosed(tolerance)
                   && new SingleToothSketch(1, Width, PartName, InnerLoop, null).IsClosed(tolerance);
        }
    }
}
