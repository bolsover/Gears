using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>
    /// Gear ratio and speed report of a solved gear train. All values are rounded to
    /// <see cref="GearPrecision.DecimalPlaces"/> decimal places.
    /// </summary>
    public sealed class GearTrainReport
    {
        public GearTrainReport(
            string inputShaftId,
            double inputSpeedRpm,
            string outputShaftId,
            double? overallRatio,
            IReadOnlyList<ShaftSpeedRow> shafts,
            IReadOnlyList<GearSpeedRow> gears,
            IReadOnlyList<GearStageRow> stages,
            IReadOnlyList<string> warnings)
        {
            InputShaftId = inputShaftId;
            InputSpeedRpm = inputSpeedRpm;
            OutputShaftId = outputShaftId;
            OverallRatio = overallRatio;
            Shafts = shafts;
            Gears = gears;
            Stages = stages;
            Warnings = warnings;
        }

        public string InputShaftId { get; }
        public double InputSpeedRpm { get; }

        /// <summary>The shaft that the overall ratio refers to; null when the train has a single shaft.</summary>
        public string OutputShaftId { get; }

        /// <summary>Input speed divided by output speed (signed, negative when the direction reverses); null when not available.</summary>
        public double? OverallRatio { get; }

        public IReadOnlyList<ShaftSpeedRow> Shafts { get; }
        public IReadOnlyList<GearSpeedRow> Gears { get; }
        public IReadOnlyList<GearStageRow> Stages { get; }
        public IReadOnlyList<string> Warnings { get; }

        /// <summary>Formats the report as plain text (invariant culture).</summary>
        public string ToText()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine($"Gear train report - input shaft '{InputShaftId}' at {InputSpeedRpm.ToString("0.###", ci)} rpm");
            sb.AppendLine();

            sb.AppendLine("Stages");
            if (Stages.Count == 0) sb.AppendLine("  (none)");
            foreach (var s in Stages)
            {
                sb.AppendLine(
                    $"  {s.DriverId} -> {s.DrivenId}: tooth ratio {s.ToothRatio.ToString("0.0000000", ci)}, " +
                    $"speed ratio {s.SpeedRatio.ToString("0.0000000", ci)}, centre distance {s.CentreDistance.ToString("0.0000000", ci)} mm" +
                    (s.CentreDistanceFixed ? " (fixed)" : string.Empty));
                if (s.WorkingPressureAngleDeg.HasValue)
                {
                    sb.AppendLine(
                        $"      working pressure angle {Format(s.WorkingPressureAngleDeg, ci)} deg, " +
                        $"working backlash {Format(s.WorkingBacklash, ci)} mm, contact ratio {Format(s.ContactRatio, ci)}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("Shafts");
            foreach (var s in Shafts)
            {
                sb.AppendLine(
                    $"  {s.ShaftId}: {Format(s.SpeedRpm, ci)} {s.Unit} ({s.Direction}), ratio to input {Format(s.RatioToInput, ci)}");
            }

            sb.AppendLine();
            sb.AppendLine("Gears");
            foreach (var g in Gears)
            {
                sb.AppendLine(
                    $"  {g.GearId} [{g.Role}] on {g.ShaftId}: z={g.Teeth}, d={g.PitchDiameter.ToString("0.0000000", ci)} mm, " +
                    $"{Format(g.SpeedRpm, ci)} rpm, pitch line velocity {Format(g.PitchLineVelocity, ci)} m/s");
            }

            sb.AppendLine();
            sb.AppendLine(OverallRatio.HasValue
                ? $"Overall ratio (input / '{OutputShaftId}'): {OverallRatio.Value.ToString("0.0000000", ci)}"
                : "Overall ratio: not available");

            foreach (var w in Warnings)
            {
                sb.AppendLine($"Warning: {w}");
            }

            return sb.ToString();
        }

        private static string Format(double? value, CultureInfo ci)
        {
            return value.HasValue ? value.Value.ToString("0.0000000", ci) : "-";
        }
    }
}
