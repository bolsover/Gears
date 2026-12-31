using System;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>
    /// Describes that one gear (the driver) meshes with another (the driven gear).
    /// The solved result is populated by <see cref="GearAssembly.Solve"/>.
    /// </summary>
    public sealed class GearMeshRelation
    {
        private double _efficiency = 1.0;

        public GearMeshRelation(GearComponent driver, GearComponent driven, MeshType meshType)
        {
            Driver = driver ?? throw new ArgumentNullException(nameof(driver));
            Driven = driven ?? throw new ArgumentNullException(nameof(driven));
            MeshType = meshType;
        }

        public GearComponent Driver { get; }
        public GearComponent Driven { get; }
        public MeshType MeshType { get; }

        /// <summary>Power efficiency of this mesh (0 &lt; efficiency &lt;= 1); ideal by default.</summary>
        public double Efficiency
        {
            get => _efficiency;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0.0 || value > 1.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "A transmission efficiency must be greater than zero and at most one.");
                }

                _efficiency = value;
            }
        }

        /// <summary>
        /// Direction of the line of centres from the driver shaft to the driven shaft, in degrees, measured anticlockwise
        /// from the driver shaft's local X axis within its XY plane. Zero keeps the driven shaft on the X axis.
        /// Use it to branch a gear train in different directions.
        /// </summary>
        public double CentreLineAngleDeg { get; set; }

        /// <summary>
        /// Working centre distance (mm) chosen by the user, or null to derive it from the gears' profile shifts. Only
        /// parallel-axis meshes support it. A value other than the derived distance changes the working pressure angle,
        /// the working backlash and the contact ratio of the pair (a larger distance adds backlash to an external pair
        /// and removes it from an internal pair).
        /// </summary>
        public double? CentreDistanceOverride { get; set; }

        /// <summary>
        /// Angle between the driver shaft and the driven shaft in degrees. Only a <see cref="Assemblies.MeshType.CrossedHelical"/> mesh uses it, and
        /// it must match the helix angles and hands of the two gears (the sum of the helix angles for the same hand, their difference for
        /// opposite hands). Zero for the other mesh types.
        /// </summary>
        public double ShaftAngleDeg { get; set; }

        /// <summary>
        /// Offset of the pinion shaft from the gear shaft in mm, along the common perpendicular of the two shafts; positive or negative for the two sides.
        /// Only a <see cref="Assemblies.MeshType.Hypoid"/> mesh uses it, and it must not be zero. Zero for the other mesh types.
        /// </summary>
        public double OffsetMm { get; set; }

        /// <summary>The solved centre distance, phase and pair data; null until the assembly has been solved.</summary>
        public MeshResult Result { get; internal set; }
    }
}
