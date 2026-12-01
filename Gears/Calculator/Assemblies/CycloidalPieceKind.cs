using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{
    /// <summary>The kinds of piece that make up the outline of a cycloidal gear.</summary>
    public enum CycloidalPieceKind
    {
        Line,

        /// <summary>A circular arc about <see cref="CycloidalPiece.Centre"/>, anticlockwise from start to end.</summary>
        Arc
    }
}
