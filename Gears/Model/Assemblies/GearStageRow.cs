using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>One meshing stage: a driver gear and the gear it drives.</summary>
    public sealed class GearStageRow
    {
        public GearStageRow(string driverId, string drivenId, double toothRatio, double speedRatio, double centreDistance)
            : this(driverId, drivenId, toothRatio, speedRatio, centreDistance, null, null, null, false)
        {
        }

        public GearStageRow(
            string driverId,
            string drivenId,
            double toothRatio,
            double speedRatio,
            double centreDistance,
            double? workingPressureAngleDeg,
            double? workingBacklash,
            double? contactRatio,
            bool centreDistanceFixed)
        {
            DriverId = driverId;
            DrivenId = drivenId;
            ToothRatio = toothRatio;
            SpeedRatio = speedRatio;
            CentreDistance = centreDistance;
            WorkingPressureAngleDeg = workingPressureAngleDeg;
            WorkingBacklash = workingBacklash;
            ContactRatio = contactRatio;
            CentreDistanceFixed = centreDistanceFixed;
        }

        public string DriverId { get; }
        public string DrivenId { get; }

        /// <summary>Driven teeth divided by driver teeth.</summary>
        public double ToothRatio { get; }

        /// <summary>Driven speed divided by driver speed; negative when the rotation direction reverses.</summary>
        public double SpeedRatio { get; }

        /// <summary>Working centre distance (mm).</summary>
        public double CentreDistance { get; }

        /// <summary>True when the centre distance was set by the user instead of being derived from the profile shifts.</summary>
        public bool CentreDistanceFixed { get; }

        /// <summary>Working (transverse) pressure angle in degrees; null for meshes that have no involute pair data.</summary>
        public double? WorkingPressureAngleDeg { get; }

        /// <summary>Circular backlash on the working pitch circles (mm); negative means the teeth jam. Null when not available.</summary>
        public double? WorkingBacklash { get; }

        /// <summary>Total contact ratio; null when not available.</summary>
        public double? ContactRatio { get; }
    }
}
