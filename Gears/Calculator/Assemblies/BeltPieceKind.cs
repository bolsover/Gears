using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{
    /// <summary>The kinds of piece that make up the toothed inner edge of a timing belt.</summary>
    public enum BeltPieceKind
    {
        Line,

        /// <summary>A circular arc about <see cref="BeltPiece.Centre"/>, anticlockwise from start to end.</summary>
        Arc,

        /// <summary>A smooth curve through <see cref="BeltPiece.Points"/>.</summary>
        Spline
    }
}
