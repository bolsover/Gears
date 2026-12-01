using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>One sketch figure. All coordinates are in Alibre sketch units (centimetres).</summary>
    public sealed class ToothSketchFigure
    {
        public ToothSketchFigure(ToothSketchFigureKind kind, string name, double startX, double startY, double endX, double endY,
            double centreX = 0.0, double centreY = 0.0, IReadOnlyList<GearPoint> points = null)
        {
            Kind = kind;
            Name = name;
            StartX = startX;
            StartY = startY;
            EndX = endX;
            EndY = endY;
            CentreX = centreX;
            CentreY = centreY;
            Points = points;
        }

        public ToothSketchFigureKind Kind { get; }
        public string Name { get; }
        public double StartX { get; }
        public double StartY { get; }
        public double EndX { get; }
        public double EndY { get; }
        public double CentreX { get; }
        public double CentreY { get; }

        /// <summary>The interpolation points of a spline (first and last are the start and end); null for other kinds.</summary>
        public IReadOnlyList<GearPoint> Points { get; }
    }
}
