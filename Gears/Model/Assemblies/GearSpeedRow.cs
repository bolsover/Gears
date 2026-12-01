using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>Speed of one gear of a gear train.</summary>
    public sealed class GearSpeedRow
    {
        public GearSpeedRow(string gearId, string shaftId, string role, int teeth, double pitchDiameter, double? speedRpm, double? pitchLineVelocity)
        {
            GearId = gearId;
            ShaftId = shaftId;
            Role = role;
            Teeth = teeth;
            PitchDiameter = pitchDiameter;
            SpeedRpm = speedRpm;
            PitchLineVelocity = pitchLineVelocity;
        }

        public string GearId { get; }
        public string ShaftId { get; }

        /// <summary>"Input", "Driver", "Driven", "Idler" or "Compound".</summary>
        public string Role { get; }

        public int Teeth { get; }

        /// <summary>Pitch diameter (mm).</summary>
        public double PitchDiameter { get; }

        public double? SpeedRpm { get; }

        /// <summary>Speed of the pitch circle (m/s); null when the speed is unknown.</summary>
        public double? PitchLineVelocity { get; }
    }
}
