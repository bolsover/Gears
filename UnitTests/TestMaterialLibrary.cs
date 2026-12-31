using Bolsover.Gears.Calculator.Analysis;
using Bolsover.Gears.Gui.Presenters;
using Bolsover.Gears.Gui.Views;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class TestMaterialLibrary
    {
        private sealed class FakeView : IGearTrainView
        {
            public double InputSpeedRpm => 1000.0;

            public void ShowTree(TrainTreeNode root, object selectedTag)
            {
            }

            public void ShowSelection(object selectedTag)
            {
            }

            public void ShowProperties(object properties)
            {
            }

            public void ShowScene(AssemblyScene scene, System.Collections.Generic.IReadOnlyCollection<object> selectedItems,
                System.Collections.Generic.ISet<GearComponent> hiddenGears)
            {
            }

            public void ShowReport(GearTrainReport report)
            {
            }

            public void ShowAnalysis(PowerFlowReport analysis)
            {
            }

            public void ShowInputSpeed(double inputSpeedRpm)
            {
            }

            public void ShowMessage(string message, bool isError)
            {
            }
        }

        [Test]
        public void TestBuiltInMaterials_HaveTraceableStressLimits_AndReferenceOnlyBronzeIsNotRated()
        {
            Assert.AreEqual(5, MaterialLibrary.BuiltInMaterials.Count);

            var throughHardened = MaterialLibrary.Find(null, MaterialLibrary.ThroughHardenedAlloySteelId);
            Assert.AreEqual(766.9, throughHardened.ContactStressLimitMpa.Value, 1e-9);
            Assert.AreEqual(314.5, throughHardened.BendingStressLimitMpa.Value, 1e-9);
            StringAssert.Contains("ISO 6336-5:2016", throughHardened.StrengthSource);

            var caseHardened = MaterialLibrary.Find(null, MaterialLibrary.CaseHardenedSteelId);
            Assert.AreEqual(1500.0, caseHardened.ContactStressLimitMpa.Value, 1e-9);
            Assert.AreEqual(425.0, caseHardened.BendingStressLimitMpa.Value, 1e-9);
            StringAssert.Contains("ISO 6336-5:2016", caseHardened.StrengthSource);

            var nitrided = MaterialLibrary.Find(null, MaterialLibrary.NitridedSteelId);
            Assert.AreEqual(1250.0, nitrided.ContactStressLimitMpa.Value, 1e-9);
            Assert.AreEqual(420.0, nitrided.BendingStressLimitMpa.Value, 1e-9);
            StringAssert.Contains("ISO 6336-5:2016", nitrided.StrengthSource);

            var castIron = MaterialLibrary.Find(null, MaterialLibrary.NodularCastIronId);
            Assert.AreEqual(569.5, castIron.ContactStressLimitMpa.Value, 1e-9);
            Assert.AreEqual(206.5, castIron.BendingStressLimitMpa.Value, 1e-9);
            StringAssert.Contains("ISO 6336-5:2016", castIron.StrengthSource);

            var bronze = MaterialLibrary.Find(null, MaterialLibrary.BronzeReferenceId);
            Assert.IsTrue(bronze.IsReferenceOnly);
            Assert.IsFalse(MaterialLibrary.IsRated(bronze));
            StringAssert.Contains("manufacturer", bronze.StrengthSource.ToLowerInvariant());
        }

        [Test]
        public void TestFind_MissingOrUnknownMaterial_IsNotRated()
        {
            Assert.IsNull(MaterialLibrary.Find(null, null));
            Assert.IsNull(MaterialLibrary.Find(null, "unknown-material"));
            Assert.IsFalse(MaterialLibrary.IsRated(null));
        }

        [Test]
        public void TestAddCustomMaterial_RejectsMissingAndDuplicateIds()
        {
            var assembly = new GearAssembly();
            var custom = new GearMaterial
            {
                Id = "customer-42crmo4",
                Name = "42CrMo4, customer heat treatment",
                ContactStressLimitMpa = 1100.0,
                BendingStressLimitMpa = 400.0,
                StrengthSource = "Customer test report TR-17"
            };

            MaterialLibrary.AddCustomMaterial(assembly, custom);

            Assert.AreSame(custom, MaterialLibrary.Find(assembly, custom.Id));
            Assert.IsTrue(MaterialLibrary.IsRated(custom));
            Assert.Throws<System.ArgumentException>(() => MaterialLibrary.AddCustomMaterial(assembly, custom));
            Assert.Throws<System.ArgumentException>(() => MaterialLibrary.AddCustomMaterial(assembly, new GearMaterial()));
            Assert.Throws<System.ArgumentException>(() => MaterialLibrary.AddCustomMaterial(assembly, new GearMaterial
            {
                Id = MaterialLibrary.CaseHardenedSteelId,
                Name = "Duplicate built-in",
                ContactStressLimitMpa = 1000.0,
                BendingStressLimitMpa = 300.0,
                StrengthSource = "Customer test report TR-18"
            }));
        }

        [Test]
        public void TestAssemblyRoundTrip_PreservesMaterialGradeAndCustomMaterial()
        {
            var assembly = new GearAssembly();
            var gear = new InvoluteGearComponent("g1")
            {
                MaterialId = "customer-42crmo4",
                AccuracyGrade = 6
            };
            assembly.AddShaft(new Shaft("s1")).Mount(gear);
            MaterialLibrary.AddCustomMaterial(assembly, new GearMaterial
            {
                Id = gear.MaterialId,
                Name = "42CrMo4, customer heat treatment",
                ContactStressLimitMpa = 1100.0,
                BendingStressLimitMpa = 400.0,
                StrengthSource = "Customer test report TR-17"
            });

            var loaded = AssemblySerializer.FromJson(AssemblySerializer.ToJson(assembly));
            var loadedGear = loaded.Shafts[0].Mounts[0].Component;
            var loadedMaterial = MaterialLibrary.Find(loaded, loadedGear.MaterialId);

            Assert.AreEqual(gear.MaterialId, loadedGear.MaterialId);
            Assert.AreEqual(6, loadedGear.AccuracyGrade);
            Assert.IsNotNull(loadedMaterial);
            Assert.AreEqual(1100.0, loadedMaterial.ContactStressLimitMpa.Value, 1e-9);
            Assert.AreEqual("Customer test report TR-17", loadedMaterial.StrengthSource);
        }

        [Test]
        public void TestLegacyAssembly_WithoutMaterialFields_DefaultsToUnknownAndGradeEight()
        {
            const string json =
                "{\"Version\":1,\"Shafts\":[{\"Id\":\"s1\",\"Origin\":[0,0,0],\"Axis\":[0,0,1],\"Reference\":[1,0,0],\"Gears\":[{\"Id\":\"g1\",\"Type\":\"Involute\",\"Module\":2,\"PressureAngleDeg\":20,\"FaceWidth\":15,\"Teeth\":20}]}],\"Relations\":[]}";

            var assembly = AssemblySerializer.FromJson(json);
            var gear = assembly.Shafts[0].Mounts[0].Component;

            Assert.IsNull(gear.MaterialId);
            Assert.AreEqual(GearComponent.DefaultAccuracyGrade, gear.AccuracyGrade);
            Assert.IsNull(MaterialLibrary.Find(assembly, gear.MaterialId));
        }

        [Test]
        public void TestGearProperties_MaterialAndGradeAreEditableForInvoluteAndOtherGearTypes()
        {
            var presenter = new GearTrainPresenter(new FakeView());
            var involute = new InvoluteGearComponent("g1");
            var involuteMount = new Shaft("s1").Mount(involute);
            var involuteProperties = new GearNodeProperties(presenter, involute, involuteMount, null);
            involuteProperties.MaterialId = MaterialLibrary.CaseHardenedSteelId;
            involuteProperties.AccuracyGrade = 5;

            Assert.AreEqual(MaterialLibrary.CaseHardenedSteelId, involute.MaterialId);
            Assert.AreEqual(5, involute.AccuracyGrade);

            var bevel = new BevelGearComponent("b1");
            var bevelMount = new Shaft("s2").Mount(bevel);
            ComponentNodePropertiesBase bevelProperties = new BevelNodeProperties(presenter, bevel, bevelMount, null);
            bevelProperties.MaterialId = "customer-42crmo4";
            bevelProperties.AccuracyGrade = 11;

            Assert.AreEqual("customer-42crmo4", bevel.MaterialId);
            Assert.AreEqual(11, bevel.AccuracyGrade);
        }

        [Test]
        public void TestDesignCaseProperties_ExposeCustomMaterialsForEditing()
        {
            var presenter = new GearTrainPresenter(new FakeView());
            var properties = new DesignCaseNodeProperties(presenter);
            var customMaterial = new GearMaterial { Id = "customer-material", Name = "Customer steel" };

            Assert.AreSame(presenter.Assembly.CustomMaterials, properties.CustomMaterials);

            properties.CustomMaterials = new System.Collections.Generic.List<GearMaterial> { customMaterial };

            Assert.AreSame(customMaterial, presenter.Assembly.CustomMaterials[0]);
        }

        [Test]
        public void TestAccuracyGrade_StaysWithinTheIso1328GradeRange()
        {
            var gear = new InvoluteGearComponent("g1") { AccuracyGrade = 0 };
            Assert.AreEqual(GearComponent.MinimumAccuracyGrade, gear.AccuracyGrade);

            gear.AccuracyGrade = 12;
            Assert.AreEqual(GearComponent.MaximumAccuracyGrade, gear.AccuracyGrade);
        }
    }
}