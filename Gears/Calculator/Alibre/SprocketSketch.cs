using System;
using System.Collections.Generic;
using System.Globalization;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// The plan for exporting one ISO 606 sprocket to Alibre. <see cref="Tooth"/> is the closed sketch of one tooth cell: a wedge one
    /// pitch wide, centred on a tooth gap, bounded by two radial lines to the axis, two arcs of the tip circle (none for a pointed tooth),
    /// the two tooth flank arcs and the roller seating arc. It is extruded about the sketch plane (mid-plane) to the width and patterned
    /// about the Z axis, and the copies tile into the solid sprocket. When there is a hub, <see cref="Hub"/> is the rectangle of the hub on
    /// the positive side, in the plane that holds the Z axis; it is revolved about the axis. When there is a bore, <see cref="BoreRadius"/>
    /// is the radius of a circle that is cut through the whole body. <see cref="Relief"/> is the closed sketch of the tooth side relief
    /// on the positive side, in the same plane as the hub; it is revolved about the axis as a cut and mirrored about the XY plane. All
    /// lengths are in Alibre units (centimetres); the toothed width runs from z = -width / 2 to z = width / 2.
    /// </summary>
    public sealed class SprocketSketch
    {
        public SprocketSketch(SingleToothSketch tooth, IReadOnlyList<ToothSketchFigure> hub, double boreRadius, double boreDepth,
            IReadOnlyList<ToothSketchFigure> relief = null)
        {
            Tooth = tooth ?? throw new ArgumentNullException(nameof(tooth));
            Hub = hub;
            BoreRadius = boreRadius;
            BoreDepth = boreDepth;
            Relief = relief;
        }

        /// <summary>The wedge of one tooth cell, with the number of teeth, the width and the part name.</summary>
        public SingleToothSketch Tooth { get; }

        /// <summary>
        /// The closed rectangle of the hub on the positive side (null for a sprocket without a hub), in the axial plane: sketch x is the
        /// radius and sketch y is the position along the axis. It is revolved about the axis.
        /// </summary>
        public IReadOnlyList<ToothSketchFigure> Hub { get; }

        public bool HasHub => Hub != null;

        /// <summary>
        /// The closed profile of the material removed by the tooth side relief on the positive side (null for none), in the axial plane:
        /// sketch x is the radius and sketch y is the position along the axis. An arc of the tooth radius r3 is tangent to the tooth side
        /// face and cuts it back by the radius width C at the tip circle; three lines close the profile outside the tip circle. It is
        /// revolved about the axis as a cut and the cut is mirrored about the mid-plane.
        /// </summary>
        public IReadOnlyList<ToothSketchFigure> Relief { get; }

        public bool HasRelief => Relief != null;

        /// <summary>True when the relief profile is a closed loop (or there is no relief).</summary>
        public bool IsReliefClosed(double tolerance = 1e-6)
        {
            if (Relief == null) return true;
            return new SingleToothSketch(1, 1.0, "relief", Relief, null).IsClosed(tolerance);
        }

        /// <summary>Radius of the bore (zero for none).</summary>
        public double BoreRadius { get; }

        /// <summary>Total depth of the through cut of the bore, centred on the mid-plane: more than the length of the body.</summary>
        public double BoreDepth { get; }

        public bool HasBore => BoreRadius > 0.0;

        /// <summary>True when the hub rectangle is a closed loop (or there is no hub).</summary>
        public bool IsHubClosed(double tolerance = 1e-6)
        {
            if (Hub == null) return true;
            return new SingleToothSketch(1, 1.0, "hub", Hub, null).IsClosed(tolerance);
        }
    }
}
