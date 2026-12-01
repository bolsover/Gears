using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>Speed of one shaft in a gear train. Speeds are signed: positive turns like the input shaft.</summary>
    public sealed class ShaftSpeedRow
    {
        public ShaftSpeedRow(string shaftId, double? speedRpm, double? ratioToInput, bool isLinear = false)
        {
            ShaftId = shaftId;
            SpeedRpm = speedRpm;
            RatioToInput = ratioToInput;
            IsLinear = isLinear;
        }

        public string ShaftId { get; }

        /// <summary>True for the carrier of a rack: the speed is then a linear speed in mm/min instead of rpm.</summary>
        public bool IsLinear { get; }

        /// <summary>The unit of <see cref="SpeedRpm"/>: "rpm", or "mm/min" for a rack carrier.</summary>
        public string Unit => IsLinear ? "mm/min" : "rpm";

        /// <summary>Shaft speed (rpm, or mm/min when <see cref="IsLinear"/>); null when the shaft is not connected to the input shaft.</summary>
        public double? SpeedRpm { get; }

        /// <summary>Input speed divided by this shaft's speed (greater than 1 is a speed reduction); null when unknown.</summary>
        public double? RatioToInput { get; }

        /// <summary>"Same as input", "Opposite to input" or "Not connected".</summary>
        public string Direction => !SpeedRpm.HasValue
            ? "Not connected"
            : (SpeedRpm.Value < 0 ? "Opposite to input" : "Same as input");
    }
}
