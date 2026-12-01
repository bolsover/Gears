using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>One line or arc of the outline of a cycloidal gear (millimetres, in the gear plane).</summary>
    public sealed class CycloidalPiece
    {
        public CycloidalPiece(CycloidalPieceKind kind, string name, GearPoint start, GearPoint end, GearPoint centre)
        {
            Kind = kind;
            Name = name;
            Start = start;
            End = end;
            Centre = centre;
        }

        public CycloidalPieceKind Kind { get; }
        public string Name { get; }
        public GearPoint Start { get; }
        public GearPoint End { get; }

        /// <summary>Centre of an arc; not used for a line.</summary>
        public GearPoint Centre { get; }
    }
}
