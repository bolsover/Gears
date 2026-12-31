using System.Linq;
using System.Text.RegularExpressions;
using Bolsover.Gears.Calculator.Analysis;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    /// <summary>Power flow through gears, synchronous belts and roller chains.</summary>
    [TestFixture]
    public class TestPowerFlow
    {
        [Test]
        public void TestPowerFlow_ThreeToOneGearPair_CalculatesInputAndOutputTorque()
        {
            var assembly = new GearAssembly();
            var inputShaft = assembly.AddShaft(new Shaft("S1"));
            var outputShaft = assembly.AddShaft(new Shaft("S2"));
            var driver = MountGear(inputShaft, "G1", 20);
            var driven = MountGear(outputShaft, "G2", 60);
            assembly.AddRelation(driver, driven);

            var report = PowerFlowAnalyzer.Analyze(assembly, new DesignCase { InputPowerKw = 10.0, InputSpeedRpm = 1000.0 });

            var input = report.Shafts.Single(row => row.ShaftId == inputShaft.Id);
            var output = report.Shafts.Single(row => row.ShaftId == outputShaft.Id);
            Assert.AreEqual(95.49297, input.TorqueNm.Value, 0.001);
            Assert.AreEqual(-1000.0 / 3.0, output.Speed.Value, 1e-6);
            Assert.AreEqual(286.4789, output.TorqueNm.Value, 0.001);
            Assert.AreEqual(10.0, report.OutputPowerKw, 1e-9);
        }

        [Test]
        public void TestPowerFlow_MixedGearBeltAndChain_PropagatesSpeedAndTransmissionLosses()
        {
            var assembly = new GearAssembly();
            var shaft1 = assembly.AddShaft(new Shaft("S1"));
            var shaft2 = assembly.AddShaft(new Shaft("S2"));
            var shaft3 = assembly.AddShaft(new Shaft("S3"));
            var shaft4 = assembly.AddShaft(new Shaft("S4"));
            var gear1 = MountGear(shaft1, "G1", 20);
            var gear2 = MountGear(shaft2, "G2", 40);
            var driverPulley = new HtdPulleyComponent("P1") { Series = HtdSeries.Htd5M, Teeth = 20, FaceWidth = 12.0 };
            var drivenPulley = new HtdPulleyComponent("P2") { Series = HtdSeries.Htd5M, Teeth = 30, FaceWidth = 12.0 };
            var driverSprocket = new SprocketComponent("C1") { Series = ChainSeries.B08, Teeth = 19 };
            var drivenSprocket = new SprocketComponent("C2") { Series = ChainSeries.B08, Teeth = 38 };
            shaft2.Mount(driverPulley);
            shaft3.Mount(drivenPulley);
            shaft3.Mount(driverSprocket);
            shaft4.Mount(drivenSprocket);

            assembly.AddRelation(gear1, gear2).Efficiency = 0.9;
            assembly.AddBelt(new TimingBelt("B1", driverPulley, drivenPulley, 200.0) { Efficiency = 0.8 });
            assembly.AddChain(new RollerChain("C1", driverSprocket, drivenSprocket, 200.0) { Efficiency = 0.95 });

            var report = PowerFlowAnalyzer.Analyze(assembly, new DesignCase { InputPowerKw = 10.0, InputSpeedRpm = 1000.0 });

            Assert.AreEqual(-500.0, report.Shafts.Single(row => row.ShaftId == shaft2.Id).Speed.Value, 1e-6);
            Assert.AreEqual(-1000.0 / 3.0, report.Shafts.Single(row => row.ShaftId == shaft3.Id).Speed.Value, 1e-6);
            Assert.AreEqual(-500.0 / 3.0, report.Shafts.Single(row => row.ShaftId == shaft4.Id).Speed.Value, 1e-6);
            Assert.AreEqual(6.84, report.OutputPowerKw, 1e-9);
        }

        [Test]
        public void TestPowerFlow_MultipleOutputShafts_NormalizesOutputShares()
        {
            var assembly = new GearAssembly();
            var inputShaft = assembly.AddShaft(new Shaft("S1"));
            var outputShaft1 = assembly.AddShaft(new Shaft("S2") { OutputShare = 1.0 });
            var outputShaft2 = assembly.AddShaft(new Shaft("S3") { OutputShare = 3.0 });
            var driver = MountGear(inputShaft, "G1", 20);
            var driven1 = MountGear(outputShaft1, "G2", 40);
            var driven2 = MountGear(outputShaft2, "G3", 40);
            assembly.AddRelation(driver, driven1, MeshType.Parallel, 0.0);
            assembly.AddRelation(driver, driven2, MeshType.Parallel, 90.0);

            var report = PowerFlowAnalyzer.Analyze(assembly, new DesignCase { InputPowerKw = 12.0, InputSpeedRpm = 1000.0 });

            Assert.AreEqual(3.0, report.Shafts.Single(row => row.ShaftId == outputShaft1.Id).PowerKw.Value, 1e-9);
            Assert.AreEqual(9.0, report.Shafts.Single(row => row.ShaftId == outputShaft2.Id).PowerKw.Value, 1e-9);
        }

        [Test]
        public void TestAssemblySerializer_StoresDesignCaseAndOutputShares()
        {
            var assembly = new GearAssembly
            {
                DesignCase = new DesignCase
                {
                    InputPowerKw = 8.5,
                    InputSpeedRpm = 735.0,
                    ApplicationFactor = 1.4,
                    RequiredLifeHours = 12000.0,
                    FaceLoadFactor = 1.25,
                    TransverseBendingLoadFactor = 1.42,
                    MinPittingSafety = 1.1,
                    MinBendingSafety = 1.5
                }
            };
            assembly.AddShaft(new Shaft("S1") { OutputShare = 2.5 });

            var loaded = AssemblySerializer.FromJson(AssemblySerializer.ToJson(assembly));

            Assert.AreEqual(735.0, loaded.DesignCase.InputSpeedRpm, 1e-9);
            Assert.AreEqual(8.5, loaded.DesignCase.InputPowerKw, 1e-9);
            Assert.AreEqual(1.42, loaded.DesignCase.TransverseBendingLoadFactor, 1e-9);
            Assert.AreEqual(2.5, loaded.Shafts[0].OutputShare, 1e-9);
        }

        [Test]
        public void TestAssemblySerializer_OldDesignCaseWithoutBendingTransverseFactor_LoadsDefault()
        {
            var assembly = new GearAssembly { DesignCase = new DesignCase { InputPowerKw = 3.0 } };
            var oldJson = Regex.Replace(AssemblySerializer.ToJson(assembly), @",\s*""TransverseBendingLoadFactor""\s*:\s*[-+0-9.eE]+", string.Empty);

            var loaded = AssemblySerializer.FromJson(oldJson);

            Assert.AreEqual(1.35, loaded.DesignCase.TransverseBendingLoadFactor, 1e-9);
        }

        [Test]
        public void TestAssemblySerializer_OldFileWithoutAnalysisFields_LoadsWithDefaults()
        {
            var assembly = new GearAssembly();
            assembly.AddShaft(new Shaft("S1"));
            var oldJson = Regex.Replace(AssemblySerializer.ToJson(assembly), @",\s*""OutputShare""\s*:\s*[-+0-9.eE]+", string.Empty);

            var loaded = AssemblySerializer.FromJson(oldJson);

            Assert.IsNull(loaded.DesignCase);
            Assert.AreEqual(1.0, loaded.Shafts[0].OutputShare, 1e-9);
        }

        private static InvoluteGearComponent MountGear(Shaft shaft, string id, int teeth)
        {
            var gear = new InvoluteGearComponent(id) { Module = 2.0, Teeth = teeth, FaceWidth = 10.0 };
            shaft.Mount(gear);
            return gear;
        }
    }
}