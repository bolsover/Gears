using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>A ranked, rated gear-pair design that can be materialized as a new gear train.</summary>
    public sealed class GearPairCandidate
    {
        internal GearPairCandidate(double moduleMm, int pinionTeeth, int wheelTeeth, double faceWidthMm, double helixAngleDeg,
            double centreDistanceMm, double ratio, double ratioErrorPercent, double contactRatio, double estimatedMassKg,
            string materialId, DesignCase designCase, GearPairRating rating)
        {
            ModuleMm = moduleMm;
            PinionTeeth = pinionTeeth;
            WheelTeeth = wheelTeeth;
            FaceWidthMm = faceWidthMm;
            HelixAngleDeg = helixAngleDeg;
            CentreDistanceMm = centreDistanceMm;
            Ratio = ratio;
            RatioErrorPercent = ratioErrorPercent;
            ContactRatio = contactRatio;
            EstimatedMassKg = estimatedMassKg;
            MaterialId = materialId;
            DesignCase = Copy(designCase);
            Rating = rating;
        }

        public double ModuleMm { get; }
        public int PinionTeeth { get; }
        public int WheelTeeth { get; }
        public double FaceWidthMm { get; }
        public double HelixAngleDeg { get; }
        public double CentreDistanceMm { get; }
        public double Ratio { get; }
        public double RatioErrorPercent { get; }
        public double ContactRatio { get; }
        public double EstimatedMassKg { get; }
        public string MaterialId { get; }
        public DesignCase DesignCase { get; }
        public GearPairRating Rating { get; }

        /// <summary>Creates a solved two-shaft train with this candidate's geometry, material and design inputs.</summary>
        public GearAssembly CreateAssembly()
        {
            var assembly = new GearAssembly { DesignCase = Copy(DesignCase) };
            var pinion = new InvoluteGearComponent("Pinion z" + PinionTeeth)
            {
                Module = ModuleMm,
                Teeth = PinionTeeth,
                FaceWidth = FaceWidthMm,
                HelixAngleDeg = HelixAngleDeg,
                HelicalDirection = "R",
                MaterialId = MaterialId
            };
            var wheel = new InvoluteGearComponent("Wheel z" + WheelTeeth)
            {
                Module = ModuleMm,
                Teeth = WheelTeeth,
                FaceWidth = FaceWidthMm,
                HelixAngleDeg = HelixAngleDeg,
                HelicalDirection = "L",
                MaterialId = MaterialId
            };

            var inputShaft = assembly.AddShaft(new Shaft("Input shaft"));
            inputShaft.Mount(pinion);
            var outputShaft = assembly.AddShaft(new Shaft("Output shaft"));
            outputShaft.Mount(wheel);
            assembly.AddRelation(pinion, wheel);
            assembly.Solve();
            return assembly;
        }

        private static DesignCase Copy(DesignCase value)
        {
            if (value == null) return null;
            return new DesignCase
            {
                InputPowerKw = value.InputPowerKw,
                InputSpeedRpm = value.InputSpeedRpm,
                ApplicationFactor = value.ApplicationFactor,
                RequiredLifeHours = value.RequiredLifeHours,
                FaceLoadFactor = value.FaceLoadFactor,
                TransverseLoadFactor = value.TransverseLoadFactor,
                TransverseBendingLoadFactor = value.TransverseBendingLoadFactor,
                ContactSurfaceFactor = value.ContactSurfaceFactor,
                DynamicFactorOverride = value.DynamicFactorOverride,
                MinPittingSafety = value.MinPittingSafety,
                MinBendingSafety = value.MinBendingSafety
            };
        }
    }
}
