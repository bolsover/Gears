namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Loads and target factors used for a gear-train analysis.</summary>
    public sealed class DesignCase
    {
        public double InputPowerKw { get; set; }
        public double InputSpeedRpm { get; set; } = 1000.0;
        public double ApplicationFactor { get; set; } = 1.25;
        public double RequiredLifeHours { get; set; } = 20000.0;
        public double FaceLoadFactor { get; set; } = 1.3;
        public double TransverseLoadFactor { get; set; } = 1.25;
        public double TransverseBendingLoadFactor { get; set; } = 1.35;
        public double ContactSurfaceFactor { get; set; } = 0.85;
        public double? DynamicFactorOverride { get; set; }
        public double MinPittingSafety { get; set; } = 1.0;
        public double MinBendingSafety { get; set; } = 1.4;
    }
}