namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Power and load at one shaft, or a reason why the load could not be determined.</summary>
    public sealed class ShaftPowerRow
    {
        public ShaftPowerRow(string shaftId, bool isLinear, double? speed, double? powerKw, double? torqueNm, double? forceN,
            PowerFlowStatus status, string reason)
        {
            ShaftId = shaftId;
            IsLinear = isLinear;
            Speed = speed;
            PowerKw = powerKw;
            TorqueNm = torqueNm;
            ForceN = forceN;
            Status = status;
            Reason = reason;
        }

        public string ShaftId { get; }
        public bool IsLinear { get; }
        public string SpeedUnit => IsLinear ? "mm/min" : "rpm";
        public double? Speed { get; }
        public double? PowerKw { get; }
        public double? TorqueNm { get; }
        public double? ForceN { get; }
        public PowerFlowStatus Status { get; }
        public string Reason { get; }
    }
}
