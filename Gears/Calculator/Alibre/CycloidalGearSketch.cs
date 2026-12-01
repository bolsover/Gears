using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// The plan for exporting one cycloidal gear to Alibre: a closed sketch of the whole gear on the XY plane (for every tooth two tip arcs,
    /// two radial flanks and a root arc, as in the Alibre cycloidal gear add-on), an optional circle for the centre hole, and a reference
    /// circle for the pitch diameter. It is extruded mid-plane to the face width, so the XY plane is the mid-plane of the gear. All lengths
    /// are in Alibre units (centimetres).
    /// </summary>
    public sealed class CycloidalGearSketch
    {
        public CycloidalGearSketch(string partName, int teeth, double width, IReadOnlyList<ToothSketchFigure> figures,
            IReadOnlyList<ToothSketchReferenceCircle> referenceCircles, double centreHoleRadius)
        {
            PartName = partName;
            Teeth = teeth;
            Width = width;
            Figures = figures;
            ReferenceCircles = referenceCircles;
            CentreHoleRadius = centreHoleRadius;
        }

        public string PartName { get; }

        public int Teeth { get; }

        /// <summary>Thickness of the extruded gear (the face width) in centimetres.</summary>
        public double Width { get; }

        /// <summary>The figures of the closed outline, in drawing order.</summary>
        public IReadOnlyList<ToothSketchFigure> Figures { get; }

        public IReadOnlyList<ToothSketchReferenceCircle> ReferenceCircles { get; }

        /// <summary>Radius of the hole through the centre in centimetres; zero for none.</summary>
        public double CentreHoleRadius { get; }

        /// <summary>True when every end point of the outline meets exactly one other end point.</summary>
        public bool IsClosed(double tolerance = 1e-6)
        {
            return new SingleToothSketch(Teeth, Width, PartName, Figures, ReferenceCircles).IsClosed(tolerance);
        }
    }
}
