using System.Linq;
using Bolsover.Gears.Calculator.Analysis;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    /// <summary>A published spur benchmark and screening-specific checks for the ISO 6336 calculator.</summary>
    [TestFixture]
    public class TestIso6336Calculator
    {
        [Test]
        public void TestRate_PublishedSpurExample_MatchesContactAndPinionBendingResults()
        {
            var rating = RatePair(
                4, 20, 40, 40.0, 0.0,
                new DesignCase
                {
                    InputPowerKw = 10.0,
                    InputSpeedRpm = 1500.0,
                    ApplicationFactor = 1.25,
                    RequiredLifeHours = 120000.0,
                    FaceLoadFactor = 2.04,
                    TransverseLoadFactor = 1.24,
                    TransverseBendingLoadFactor = 1.24,
                    ContactSurfaceFactor = 0.873678,
                    DynamicFactorOverride = 1.51
                });

            Assert.AreEqual(GearPairRatingStatus.Fail, rating.Status, "The published spur example fails on pitting.");
            Assert.AreEqual(1592.0, rating.TangentialForceN.Value, 2.0);
            Assert.AreEqual(843.11, rating.ContactStressMpa.Value, 12.0);
            Assert.AreEqual(134.82, rating.PinionRootStressMpa.Value, 4.0);
            Assert.AreEqual(0.691, rating.PinionContactSafetyFactor.Value, 0.025);
            Assert.AreEqual(3.783, rating.PinionBendingSafetyFactor.Value, 0.12);
        }

        [Test]
        public void TestRate_PublishedHelicalExample_MatchesStressResultsWithinScreeningTolerance()
        {
            // Benchmark inputs and outputs: https://www.mechanixcalc.com/gears (helical example transcript).
            var rating = RatePair(
                3, 20, 60, 50.0, 15.0,
                new DesignCase
                {
                    InputPowerKw = 15.0,
                    InputSpeedRpm = 1500.0,
                    ApplicationFactor = 1.25,
                    RequiredLifeHours = 1.0,
                    FaceLoadFactor = 1.225,
                    TransverseLoadFactor = 1.0,
                    TransverseBendingLoadFactor = 1.0,
                    ContactSurfaceFactor = 0.953,
                    DynamicFactorOverride = 1.134,
                    MinPittingSafety = 1.2,
                    MinBendingSafety = 1.4
                },
                pinionProfileShift: 0.2);

            Assert.AreEqual(GearPairRatingStatus.Pass, rating.Status);
            Assert.AreEqual(3075.0, rating.TangentialForceN.Value, 10.0);
            Assert.AreEqual(588.0, rating.ContactStressMpa.Value, 59.0);
            Assert.AreEqual(116.5, rating.PinionRootStressMpa.Value, 12.0);
            Assert.AreEqual(119.7, rating.WheelRootStressMpa.Value, 12.0);
            Assert.AreEqual(1.30, rating.PinionContactSafetyFactor.Value, 0.15);
            Assert.AreEqual(5.15, rating.PinionBendingSafetyFactor.Value, 0.7);
            Assert.AreEqual(5.01, rating.WheelBendingSafetyFactor.Value, 0.7);
            var wheelFormFactor = rating.Factors.Single(factor => factor.Member == "Wheel" && factor.Symbol == "YF");
            Assert.AreEqual(1.72, wheelFormFactor.Value, 1e-9);
            StringAssert.Contains("20-tooth-reference floor", wheelFormFactor.Origin);
        }

        [Test]
        public void TestRate_HelicalScreening_AppliesSeparateBendingLoadFactorAndRatesBothMembers()
        {
            var baseline = RatePair(
                3, 20, 60, 50.0, 15.0,
                new DesignCase
                {
                    InputPowerKw = 15.0,
                    InputSpeedRpm = 1500.0,
                    ApplicationFactor = 1.25,
                    RequiredLifeHours = 1.0,
                    FaceLoadFactor = 1.225,
                    TransverseLoadFactor = 1.27,
                    TransverseBendingLoadFactor = 1.0,
                    ContactSurfaceFactor = 0.953,
                    DynamicFactorOverride = 1.134
                },
                pinionProfileShift: 0.2);
            var rating = RatePair(
                3, 20, 60, 50.0, 15.0,
                new DesignCase
                {
                    InputPowerKw = 15.0,
                    InputSpeedRpm = 1500.0,
                    ApplicationFactor = 1.25,
                    RequiredLifeHours = 1.0,
                    FaceLoadFactor = 1.225,
                    TransverseLoadFactor = 1.27,
                    TransverseBendingLoadFactor = 1.37,
                    ContactSurfaceFactor = 0.953,
                    DynamicFactorOverride = 1.134
                },
                pinionProfileShift: 0.2);

            Assert.AreEqual(GearPairRatingStatus.Pass, rating.Status);
            Assert.AreEqual(3075.0, rating.TangentialForceN.Value, 10.0);
            Assert.AreEqual(baseline.ContactStressMpa.Value, rating.ContactStressMpa.Value, 1e-9,
                "The bending transverse factor must not affect contact stress.");
            Assert.AreEqual(1.37, rating.PinionRootStressMpa.Value / baseline.PinionRootStressMpa.Value, 1e-9);
            Assert.AreEqual(1.37, rating.WheelRootStressMpa.Value / baseline.WheelRootStressMpa.Value, 1e-9);
            Assert.Greater(rating.WheelRootStressMpa.Value, 0.0);
            Assert.Greater(rating.WheelBendingSafetyFactor.Value, 0.0);
            StringAssert.Contains("Screening result only", rating.Reason);
            Assert.AreEqual(1.27, rating.Factors.Single(factor => factor.Symbol == "KH-alpha").Value, 1e-9);
            Assert.AreEqual(1.37, rating.Factors.Single(factor => factor.Symbol == "KF-alpha").Value, 1e-9);
            StringAssert.Contains("positive profile-shift benefit is not credited",
                rating.Factors.Single(factor => factor.Symbol == "YF" && factor.Member == "Pinion").Origin);
        }

        [Test]
        public void TestRate_NegativeProfileShift_ReturnsNotRated()
        {
            var rating = RatePair(4, 20, 40, 40.0, 0.0, new DesignCase
            {
                InputPowerKw = 10.0,
                InputSpeedRpm = 1500.0
            }, pinionProfileShift: -0.1);

            Assert.AreEqual(GearPairRatingStatus.NotRated, rating.Status);
            StringAssert.Contains("negative profile shift", rating.Reason.ToLowerInvariant());
        }

        [Test]
        public void TestRate_MissingGearMaterial_ReturnsNotRated()
        {
            var rating = RatePair(4, 20, 40, 40.0, 0.0, new DesignCase
            {
                InputPowerKw = 10.0,
                InputSpeedRpm = 1500.0
            }, assignMaterial: false);

            Assert.AreEqual(GearPairRatingStatus.NotRated, rating.Status);
            StringAssert.Contains("material", rating.Reason.ToLowerInvariant());
            Assert.IsNull(rating.ContactStressMpa);
        }

        private static GearPairRating RatePair(int module, int pinionTeeth, int wheelTeeth, double faceWidth, double helixAngle,
            DesignCase designCase, double pinionProfileShift = 0.0, double wheelProfileShift = 0.0, bool assignMaterial = true)
        {
            const string materialId = "iso6336-screening-test-steel";
            var assembly = new GearAssembly { DesignCase = designCase };
            if (assignMaterial)
            {
                MaterialLibrary.AddCustomMaterial(assembly, new GearMaterial
                {
                    Id = materialId,
                    Name = "Screening benchmark steel",
                    ContactStressLimitMpa = helixAngle > 0.0 ? 800.0 : 785.0,
                    BendingStressLimitMpa = 300.0,
                    YoungsModulusMpa = 206000.0,
                    PoissonsRatio = 0.3,
                    StrengthSource = "Published worked example benchmark inputs",
                    ElasticitySource = "Steel screening input: E = 206000 MPa, nu = 0.30"
                });
            }

            var pinion = new InvoluteGearComponent("G1")
            {
                Module = module,
                Teeth = pinionTeeth,
                FaceWidth = faceWidth,
                HelixAngleDeg = helixAngle,
                HelicalDirection = "R",
                ProfileShift = pinionProfileShift,
                AccuracyGrade = helixAngle > 0.0 ? 7 : 8,
                MaterialId = assignMaterial ? materialId : null
            };
            var wheel = new InvoluteGearComponent("G2")
            {
                Module = module,
                Teeth = wheelTeeth,
                FaceWidth = faceWidth,
                HelixAngleDeg = helixAngle,
                HelicalDirection = helixAngle > 0.0 ? "L" : "R",
                ProfileShift = wheelProfileShift,
                AccuracyGrade = helixAngle > 0.0 ? 7 : 8,
                MaterialId = assignMaterial ? materialId : null
            };

            var inputShaft = assembly.AddShaft(new Shaft("S1"));
            var outputShaft = assembly.AddShaft(new Shaft("S2"));
            inputShaft.Mount(pinion);
            outputShaft.Mount(wheel);
            var relation = assembly.AddRelation(pinion, wheel);
            assembly.Solve();
            var powerFlow = PowerFlowAnalyzer.Analyze(assembly, designCase, inputShaft);

            return Iso6336Calculator.Rate(new GearPairRatingInput(assembly, relation, powerFlow, designCase));
        }
    }
}