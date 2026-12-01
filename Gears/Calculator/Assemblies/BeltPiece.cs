using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>One line, arc or spline of the inner edge of a belt (millimetres, in the driver shaft's XY plane).</summary>
    public sealed class BeltPiece
    {
        public BeltPiece(BeltPieceKind kind, string name, GearPoint start, GearPoint end, GearPoint centre, IReadOnlyList<GearPoint> points)
        {
            Kind = kind;
            Name = name;
            Start = start;
            End = end;
            Centre = centre;
            Points = points;
        }

        public BeltPieceKind Kind { get; }
        public string Name { get; }
        public GearPoint Start { get; }
        public GearPoint End { get; }

        /// <summary>Centre of an arc; not used for other kinds.</summary>
        public GearPoint Centre { get; }

        /// <summary>The points of a spline, the first being <see cref="Start"/> and the last <see cref="End"/>; null for other kinds.</summary>
        public IReadOnlyList<GearPoint> Points { get; }
    }
}
