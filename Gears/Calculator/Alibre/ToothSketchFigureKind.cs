using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>The kinds of 2D sketch figure that make up a single-tooth sketch.</summary>
    public enum ToothSketchFigureKind
    {
        Line,

        /// <summary>A circular arc about <see cref="ToothSketchFigure.CentreX"/>, <see cref="ToothSketchFigure.CentreY"/>, drawn anticlockwise from start to end.</summary>
        Arc,

        /// <summary>A B-spline through <see cref="ToothSketchFigure.Points"/>.</summary>
        Spline
    }
}
