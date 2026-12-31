using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bolsover.Gears.Calculator.Analysis;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    /// <summary>Searches and ranked candidates for the external gear-pair design assistant.</summary>
    [TestFixture]
    public class TestGearPairDesigner
    {
        [Test]
        public void TestSearch_ConstrainedPassingPair_ReturnsRankedCandidateThatCanBecomeATrain()
        {
            var requirements = SmallSearchRequirements();
            var result = GearPairDesigner.Search(requirements, CancellationToken.None);

            Assert.IsTrue(result.HasCandidates, string.Join("; ", result.RejectionSummary));
            var candidate = result.Candidates[0];
            Assert.AreEqual(2.0, candidate.ModuleMm, 1e-9);
            Assert.AreEqual(20, candidate.PinionTeeth);
            Assert.AreEqual(60, candidate.WheelTeeth);
            Assert.AreEqual(GearPairRatingStatus.Pass, candidate.Rating.Status);
            Assert.GreaterOrEqual(candidate.Rating.PinionContactSafetyFactor.Value, requirements.MinPittingSafety);
            Assert.GreaterOrEqual(candidate.Rating.WheelContactSafetyFactor.Value, requirements.MinPittingSafety);
            Assert.GreaterOrEqual(candidate.Rating.PinionBendingSafetyFactor.Value, requirements.MinBendingSafety);
            Assert.GreaterOrEqual(candidate.Rating.WheelBendingSafetyFactor.Value, requirements.MinBendingSafety);

            var assembly = candidate.CreateAssembly();
            Assert.AreEqual(2, assembly.Components.Count());
            Assert.AreEqual(2, assembly.Shafts.Count);
            Assert.AreEqual(1, assembly.Relations.Count);
            Assert.AreEqual(requirements.InputPowerKw, assembly.DesignCase.InputPowerKw, 1e-9);
            Assert.AreEqual(candidate.MaterialId, assembly.Components.ElementAt(0).MaterialId);
            Assert.AreEqual(candidate.MaterialId, assembly.Components.ElementAt(1).MaterialId);

            var powerFlow = PowerFlowAnalyzer.Analyze(assembly, assembly.DesignCase, assembly.Shafts[0]);
            var createdRating = Iso6336Calculator.Rate(new GearPairRatingInput(assembly, assembly.Relations.Single(), powerFlow, assembly.DesignCase));
            Assert.AreEqual(GearPairRatingStatus.Pass, createdRating.Status, createdRating.Reason);
            Assert.AreEqual(candidate.Rating.PinionContactSafetyFactor.Value, createdRating.PinionContactSafetyFactor.Value, 1e-9);
            Assert.AreEqual(candidate.Rating.WheelContactSafetyFactor.Value, createdRating.WheelContactSafetyFactor.Value, 1e-9);
            Assert.AreEqual(candidate.Rating.PinionBendingSafetyFactor.Value, createdRating.PinionBendingSafetyFactor.Value, 1e-9);
            Assert.AreEqual(candidate.Rating.WheelBendingSafetyFactor.Value, createdRating.WheelBendingSafetyFactor.Value, 1e-9);
        }

        [Test]
        public void TestSearch_ImpossibleRatio_ReturnsNoCandidatesAndExplainsTheLimit()
        {
            var requirements = SmallSearchRequirements();
            requirements.TargetRatio = 10.0;

            var result = GearPairDesigner.Search(requirements, CancellationToken.None);

            Assert.IsFalse(result.HasCandidates);
            StringAssert.Contains("No tooth-count combination within ratio tolerance", string.Join("; ", result.RejectionSummary));
        }

        [Test]
        public void TestSearch_UnattainableSafetyTarget_ReturnsNoCandidatesAndExplainsTheLimit()
        {
            var requirements = SmallSearchRequirements();
            requirements.MinPittingSafety = 1e9;

            var result = GearPairDesigner.Search(requirements, CancellationToken.None);

            Assert.IsFalse(result.HasCandidates);
            StringAssert.Contains("Pitting or bending safety target not met", string.Join("; ", result.RejectionSummary));
        }

        [Test]
        public void TestSearch_RanksPassingCandidatesByCentreDistanceAndMass()
        {
            var requirements = SmallSearchRequirements();
            requirements.StandardModulesMm = new List<double> { 3.0, 2.0 };

            var byCentreDistance = GearPairDesigner.Search(requirements, CancellationToken.None);
            Assert.AreEqual(2, byCentreDistance.Candidates.Count);
            Assert.Less(byCentreDistance.Candidates[0].CentreDistanceMm, byCentreDistance.Candidates[1].CentreDistanceMm);

            requirements.RankingCriterion = GearPairRankingCriterion.EstimatedMass;
            var byMass = GearPairDesigner.Search(requirements, CancellationToken.None);
            Assert.AreEqual(2, byMass.Candidates.Count);
            Assert.Less(byMass.Candidates[0].EstimatedMassKg, byMass.Candidates[1].EstimatedMassKg);
        }

        [Test]
        public void TestSearch_CancelledToken_ThrowsWithoutReturningPartialCandidates()
        {
            var requirements = SmallSearchRequirements();
            using (var cancellation = new CancellationTokenSource())
            {
                cancellation.Cancel();
                Assert.Throws<OperationCanceledException>(() => GearPairDesigner.Search(requirements, cancellation.Token));
            }
        }

        private static GearPairRequirements SmallSearchRequirements()
        {
            return new GearPairRequirements
            {
                TargetRatio = 3.0,
                RatioTolerancePercent = 0.0,
                InputPowerKw = 0.01,
                InputSpeedRpm = 1000.0,
                RequiredLifeHours = 1.0,
                MinPittingSafety = 0.1,
                MinBendingSafety = 0.1,
                MinPinionTeeth = 20,
                MaxPinionTeeth = 20,
                MaxWheelTeeth = 60,
                MinimumFaceWidthToDiameterRatio = 0.2,
                MaximumFaceWidthToDiameterRatio = 0.8,
                StandardModulesMm = new List<double> { 2.0 },
                StandardHelixAnglesDeg = new List<double> { 0.0 },
                FaceWidthModuleMultipliers = new List<int> { 10 }
            };
        }
    }
}