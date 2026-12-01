using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>The outline of a cycloidal gear as pieces for a sketch and as a closed ring of points for the 3D view.</summary>
    public sealed class CycloidalOutline
    {
        public CycloidalOutline(IReadOnlyList<CycloidalPiece> pieces, IReadOnlyList<GearPoint> ring)
        {
            Pieces = pieces;
            Ring = ring;
        }

        /// <summary>The lines and arcs of the closed outline. Each arc runs anticlockwise from its start to its end.</summary>
        public IReadOnlyList<CycloidalPiece> Pieces { get; }

        /// <summary>The points of the outline running anticlockwise, the first point not repeated.</summary>
        public IReadOnlyList<GearPoint> Ring { get; }
    }
}
