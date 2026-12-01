using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Model;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>Speeds of a planetary stage (rpm; positive is anticlockwise seen from +Z).</summary>
    public sealed class PlanetarySpeeds
    {
        public PlanetarySpeeds(
            PlanetaryMember fixedMember,
            PlanetaryMember inputMember,
            double sunRpm,
            double ringRpm,
            double carrierRpm,
            double planetRpm,
            double planetRelativeRpm,
            PlanetaryMember outputMember,
            double? overallRatio)
        {
            FixedMember = fixedMember;
            InputMember = inputMember;
            SunRpm = sunRpm;
            RingRpm = ringRpm;
            CarrierRpm = carrierRpm;
            PlanetRpm = planetRpm;
            PlanetRelativeRpm = planetRelativeRpm;
            OutputMember = outputMember;
            OverallRatio = overallRatio;
        }

        public PlanetaryMember FixedMember { get; }
        public PlanetaryMember InputMember { get; }
        public double SunRpm { get; }
        public double RingRpm { get; }
        public double CarrierRpm { get; }

        /// <summary>Speed of each planet about its own axis, seen from the ground.</summary>
        public double PlanetRpm { get; }

        /// <summary>Speed of each planet about its own axis relative to the carrier.</summary>
        public double PlanetRelativeRpm { get; }

        public PlanetaryMember OutputMember { get; }

        /// <summary>Input speed divided by output speed (signed); null when the output is the fixed member.</summary>
        public double? OverallRatio { get; }

        public string ToText()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine($"Planetary stage: {FixedMember} fixed, {InputMember} is the input, {OutputMember} is the output");
            sb.AppendLine($"  Sun:     {SunRpm.ToString("0.0000000", ci)} rpm");
            sb.AppendLine($"  Ring:    {RingRpm.ToString("0.0000000", ci)} rpm");
            sb.AppendLine($"  Carrier: {CarrierRpm.ToString("0.0000000", ci)} rpm");
            sb.AppendLine($"  Planets: {PlanetRpm.ToString("0.0000000", ci)} rpm about their own axes ({PlanetRelativeRpm.ToString("0.0000000", ci)} rpm relative to the carrier)");
            sb.AppendLine(OverallRatio.HasValue
                ? $"  Overall ratio (input / output): {OverallRatio.Value.ToString("0.0000000", ci)}"
                : "  Overall ratio: not available (the output member is fixed)");
            return sb.ToString();
        }
    }
}
