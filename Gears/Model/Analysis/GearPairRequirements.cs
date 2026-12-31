using System.Collections.Generic;

namespace Bolsover.Gears.Model.Analysis
{
    public enum GearPairRankingCriterion
    {
        CentreDistance,
        EstimatedMass
    }

    /// <summary>Inputs and search limits for one external spur or helical gear-pair design search.</summary>
    public sealed class GearPairRequirements
    {
        public const string DefaultMaterialId = "iso6336-through-hardened-alloy-mq-300hv";

        public double TargetRatio { get; set; } = 3.0;
        public double RatioTolerancePercent { get; set; } = 2.0;
        public double InputPowerKw { get; set; } = 5.0;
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
        public string MaterialId { get; set; } = DefaultMaterialId;
        public int MinPinionTeeth { get; set; } = 18;
        public int MaxPinionTeeth { get; set; } = 60;
        public int MaxWheelTeeth { get; set; } = 150;
        public double MinimumContactRatio { get; set; } = 1.2;
        public double MinimumFaceWidthToDiameterRatio { get; set; } = 0.2;
        public double MaximumFaceWidthToDiameterRatio { get; set; } = 0.8;
        public int MaximumResults { get; set; } = 50;
        public GearPairRankingCriterion RankingCriterion { get; set; } = GearPairRankingCriterion.CentreDistance;

        public IList<double> StandardModulesMm { get; set; } = new List<double>
        {
            0.5, 0.75, 1.0, 1.25, 1.5, 2.0, 2.5, 3.0, 4.0, 5.0, 6.0, 8.0, 10.0
        };

        public IList<double> StandardHelixAnglesDeg { get; set; } = new List<double> { 0.0, 15.0, 20.0, 25.0, 30.0 };
        public IList<int> FaceWidthModuleMultipliers { get; set; } = new List<int> { 6, 8, 10, 12, 16 };
    }
}
