using System;

namespace Bolsover.Gears.Calculator
{
    /// <summary>
    /// The pitch geometry of a hypoid gear pair at the mean point: pitch radii, pitch cone angles, spiral angles and the position of the
    /// apexes. The coordinates use the gear frame: the origin is the gear apex, the gear axis is +Z (from the apex towards the heel),
    /// the common perpendicular of the two axes is +Y (from the gear axis towards the pinion axis), and X completes a right handed frame.
    /// </summary>
    public sealed class HypoidPair
    {
        public int PinionTeeth { get; internal set; }
        public int GearTeeth { get; internal set; }

        /// <summary>Mean transverse module of the gear: <c>2 r2 / z2</c> (mm).</summary>
        public double MeanModule { get; internal set; }

        /// <summary>Offset of the pinion axis from the gear axis (mm), signed as given.</summary>
        public double Offset { get; internal set; }

        public double ShaftAngleDeg { get; internal set; }

        /// <summary>Pitch radius of the pinion at the mean point (mm).</summary>
        public double PinionPitchRadius { get; internal set; }

        /// <summary>Pitch radius of the gear at the mean point (mm).</summary>
        public double GearPitchRadius { get; internal set; }

        public double PinionConeAngleRad { get; internal set; }
        public double GearConeAngleRad { get; internal set; }

        public double PinionSpiralAngleDeg { get; internal set; }
        public double GearSpiralAngleDeg { get; internal set; }

        /// <summary>Offset angle in the pitch plane: the angle between the pinion and gear cone elements through the mean point (rad).</summary>
        public double OffsetAngleRad { get; internal set; }

        /// <summary>Distance from the pinion apex to the mean point (mm).</summary>
        public double PinionMeanConeDistance { get; internal set; }

        /// <summary>Distance from the gear apex to the mean point (mm).</summary>
        public double GearMeanConeDistance { get; internal set; }

        /// <summary>Mean point in the gear frame.</summary>
        public double[] MeanPoint { get; internal set; }

        /// <summary>Pinion apex in the gear frame.</summary>
        public double[] PinionApex { get; internal set; }

        /// <summary>Unit direction of the pinion axis in the gear frame, from the pinion apex towards the heel.</summary>
        public double[] PinionAxis { get; internal set; }

        public double PinionConeAngleDeg => PinionConeAngleRad * 180.0 / Math.PI;
        public double GearConeAngleDeg => GearConeAngleRad * 180.0 / Math.PI;
        public double OffsetAngleDeg => OffsetAngleRad * 180.0 / Math.PI;
    }
}
