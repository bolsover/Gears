using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>
    /// The toothed inner edge of a belt, with the points of the back of the belt that go with it. Both rings have the same number of
    /// points, run anticlockwise (first point not repeated) and lie in the plane with the driver on the origin.
    /// </summary>
    public sealed class BeltToothedLoop
    {
        public BeltToothedLoop(IReadOnlyList<BeltPiece> innerPieces, IReadOnlyList<GearPoint> innerRing, IReadOnlyList<GearPoint> outerRing, int toothCount)
        {
            InnerPieces = innerPieces;
            InnerRing = innerRing;
            OuterRing = outerRing;
            ToothCount = toothCount;
        }

        /// <summary>The closed inner edge as lines, arcs and splines in drawing order: each tooth is two edge splines, two flat flanks and a bottom spline, joined by the lands between the teeth.</summary>
        public IReadOnlyList<BeltPiece> InnerPieces { get; }

        /// <summary>The points of the inner edge (teeth tips towards the pulleys).</summary>
        public IReadOnlyList<GearPoint> InnerRing { get; }

        /// <summary>For every inner point the point on the back of the belt that lies straight out from it.</summary>
        public IReadOnlyList<GearPoint> OuterRing { get; }

        /// <summary>Number of teeth on the belt.</summary>
        public int ToothCount { get; }
    }
}
