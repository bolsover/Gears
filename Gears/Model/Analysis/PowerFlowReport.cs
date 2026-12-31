using System.Collections.Generic;

namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Calculated shaft power, torque and transmission losses for a design case.</summary>
    public sealed class PowerFlowReport
    {
        public PowerFlowReport(string inputShaftId, double inputPowerKw, double inputSpeedRpm, double outputPowerKw,
            IReadOnlyList<ShaftPowerRow> shafts, IReadOnlyList<PowerFlowConnectionRow> connections, IReadOnlyList<string> warnings)
        {
            InputShaftId = inputShaftId;
            InputPowerKw = inputPowerKw;
            InputSpeedRpm = inputSpeedRpm;
            OutputPowerKw = outputPowerKw;
            Shafts = shafts;
            Connections = connections;
            Warnings = warnings;
        }

        public string InputShaftId { get; }
        public double InputPowerKw { get; }
        public double InputSpeedRpm { get; }
        public double OutputPowerKw { get; }
        public IReadOnlyList<ShaftPowerRow> Shafts { get; }
        public IReadOnlyList<PowerFlowConnectionRow> Connections { get; }
        public IReadOnlyList<string> Warnings { get; }
    }
}
