using System.Collections.Generic;
using Bolsover.Gears.Calculator.Analysis;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class TestCalculationReport
    {
        [Test]
        public void TestBuildHtml_ContainsInputsResultsFactorsAndEncodedUserText()
        {
            const string materialId = "report-test-steel";
            var assembly = new GearAssembly
            {
                DesignCase = new DesignCase
                {
                    InputPowerKw = 10.0,
                    InputSpeedRpm = 1000.0,
                    ApplicationFactor = 1.25,
                    RequiredLifeHours = 20000.0,
                    FaceLoadFactor = 1.3
                }
            };
            MaterialLibrary.AddCustomMaterial(assembly, new GearMaterial
            {
                Id = materialId,
                Name = "Steel <grade>",
                ContactStressLimitMpa = 800.0,
                BendingStressLimitMpa = 300.0,
                StrengthSource = "Source <A & B>",
                ElasticitySource = "Supplier data"
            });
            var gear = new InvoluteGearComponent("G1") { Name = "Gear <script>", MaterialId = materialId, Teeth = 20, Module = 2.0 };
            assembly.AddShaft(new Shaft("S1")).Mount(gear);
            var powerFlow = new PowerFlowReport("S1", 10.0, 1000.0, 9.5,
                new[] { new ShaftPowerRow("S1", false, 1000.0, 10.0, 95.493, null, PowerFlowStatus.Determined, null) },
                new[] { new PowerFlowConnectionRow("S1", "S2", 0.95, 10.0, 9.5, PowerFlowStatus.Determined) },
                new[] { "Check <lubrication & temperature>." });
            var rating = new GearPairRating("Gear <script> / Wheel", "G1", "G2", GearPairRatingStatus.Pass, "Screening result",
                "G1", 1000.0, 843.125, 1.75, 1.62, 123.456, 98.765, 2.125, 1.875,
                new List<RatingFactor> { new RatingFactor("Pinion", "KH-beta", 1.3, "-", "Assumed <factor & source>") });
            var data = new CalculationReportData(assembly, null, powerFlow, new[] { rating },
                "Project <Main>", "A & B", "R<2>", "1.2.3.4");

            var html = CalculationReportBuilder.BuildHtml(data);

            StringAssert.Contains("Project &lt;Main&gt;", html);
            StringAssert.Contains("Gear &lt;script&gt;", html);
            StringAssert.DoesNotContain("<script>", html);
            StringAssert.Contains("Source &lt;A &amp; B&gt;", html);
            StringAssert.Contains("Assumed &lt;factor &amp; source&gt;", html);
            StringAssert.Contains("843.125", html);
            StringAssert.Contains("123.456", html);
            StringAssert.Contains("10", html);
            StringAssert.Contains("&lt;lubrication &amp; temperature&gt;", html);
            StringAssert.Contains("1.2.3.4", html);
        }

        [Test]
        public void TestBuildHtml_WithoutDesignCase_ExplainsMissingLoadResults()
        {
            var html = CalculationReportBuilder.BuildHtml(new CalculationReportData(new GearAssembly(), null, null, null, null, null, null, "test"));

            StringAssert.Contains("No load design case is saved", html);
            StringAssert.Contains("No strength results are available", html);
            StringAssert.Contains("Unsupported or indeterminate pairs", html);
        }

        [Test]
        public void TestBuildHtml_NullData_ThrowsArgumentNullException()
        {
            Assert.Throws<System.ArgumentNullException>(() => CalculationReportBuilder.BuildHtml(null));
        }
    }
}