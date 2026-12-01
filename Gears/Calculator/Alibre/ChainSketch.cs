using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>
    /// The plan for exporting one roller chain to Alibre. A chain is made of plates at different heights along the axis, which a sketch plane
    /// cannot reach without an offset plane, so every step is a mid-plane extrusion about the XY plane and the order of the steps leaves the
    /// right material at every height:
    /// <list type="number">
    /// <item><description>a boss of all outer links (stadium outlines, <see cref="OuterLinks"/>) over the full <see cref="OverallWidth"/>,</description></item>
    /// <item><description>a cut of the same outlines over <see cref="InnerLinkWidth"/>, which leaves the two outer plates of every outer link,</description></item>
    /// <item><description>a boss of all inner links (<see cref="InnerLinks"/>) over <see cref="InnerLinkWidth"/>, which also fills what the cut took out where an
    /// inner link overlaps an outer one round a pin,</description></item>
    /// <item><description>a cut of the inner outlines over <see cref="RollerWidth"/>, which leaves the two inner plates of every inner link,</description></item>
    /// <item><description>a boss of the <see cref="Rollers"/> over <see cref="RollerWidth"/>,</description></item>
    /// <item><description>a boss of the <see cref="Pins"/> over <see cref="OverallWidth"/>.</description></item>
    /// </list>
    /// The driver sprocket's axis is the origin and the driven sprocket lies on the line of centres, as in the 3D view. All lengths are in Alibre units
    /// (centimetres).
    /// </summary>
    public sealed class ChainSketch
    {
        public ChainSketch(string partName, int linkCount, double overallWidth, double innerLinkWidth, double rollerWidth,
            IReadOnlyList<ToothSketchFigure> outerLinks, IReadOnlyList<ToothSketchFigure> innerLinks,
            IReadOnlyList<ChainSketchCircle> rollers, IReadOnlyList<ChainSketchCircle> pins)
        {
            PartName = partName;
            LinkCount = linkCount;
            OverallWidth = overallWidth;
            InnerLinkWidth = innerLinkWidth;
            RollerWidth = rollerWidth;
            OuterLinks = outerLinks ?? throw new ArgumentNullException(nameof(outerLinks));
            InnerLinks = innerLinks ?? throw new ArgumentNullException(nameof(innerLinks));
            Rollers = rollers ?? throw new ArgumentNullException(nameof(rollers));
            Pins = pins ?? throw new ArgumentNullException(nameof(pins));
        }

        public string PartName { get; }

        public int LinkCount { get; }

        /// <summary>Width over the outer plates (cm).</summary>
        public double OverallWidth { get; }

        /// <summary>Width over the inner plates (cm).</summary>
        public double InnerLinkWidth { get; }

        /// <summary>Width of the rollers, between the inner plates (cm).</summary>
        public double RollerWidth { get; }

        /// <summary>The stadium outlines of the outer links (odd links), four figures each.</summary>
        public IReadOnlyList<ToothSketchFigure> OuterLinks { get; }

        /// <summary>The stadium outlines of the inner links (even links), four figures each.</summary>
        public IReadOnlyList<ToothSketchFigure> InnerLinks { get; }

        public IReadOnlyList<ChainSketchCircle> Rollers { get; }

        public IReadOnlyList<ChainSketchCircle> Pins { get; }

        /// <summary>True when the outlines of the outer links and of the inner links are closed loops.</summary>
        public bool IsClosed(double tolerance = 1e-6)
        {
            return new SingleToothSketch(1, 1.0, PartName, OuterLinks, null).IsClosed(tolerance)
                   && new SingleToothSketch(1, 1.0, PartName, InnerLinks, null).IsClosed(tolerance);
        }
    }
}
