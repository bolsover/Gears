namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Power transmitted across one gear mesh, belt or chain.</summary>
    public sealed class PowerFlowConnectionRow
    {
        public PowerFlowConnectionRow(string driverShaftId, string drivenShaftId, double efficiency, double? inputPowerKw, double? outputPowerKw,
            PowerFlowStatus status)
        {
            DriverShaftId = driverShaftId;
            DrivenShaftId = drivenShaftId;
            Efficiency = efficiency;
            InputPowerKw = inputPowerKw;
            OutputPowerKw = outputPowerKw;
            Status = status;
        }

        public string DriverShaftId { get; }
        public string DrivenShaftId { get; }
        public double Efficiency { get; }
        public double? InputPowerKw { get; }
        public double? OutputPowerKw { get; }
        public PowerFlowStatus Status { get; }
    }
}
