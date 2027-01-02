using System;
using System.Linq;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Gui.DragDrop;
using Bolsover.Gears.Gui.Presenters;
using Bolsover.Gears.Gui.Views;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class TestFloatingGroups
    {
        private const double Tol = 1e-6;

        private static InvoluteGearComponent Gear(string id, int teeth)
        {
            return new InvoluteGearComponent(id)
            {
                Teeth = teeth,
                Module = 2.0,
                PressureAngleDeg = 20.0,
                Clearance = 0.5
            };
        }

        private static GearAssembly CreateTwoGroups(out Shaft floatingDriver, out Shaft floatingDriven)
        {
            var assembly = new GearAssembly();
            var input = Gear("Input", 20);
            var output = Gear("Output", 30);
            var inputShaft = new Shaft("Input shaft");
            inputShaft.Mount(input);
            var outputShaft = new Shaft("Output shaft");
            outputShaft.Mount(output);

            var floatingInput = Gear("Floating input", 18);
            var floatingOutput = Gear("Floating output", 36);
            floatingDriver = new Shaft("Floating driver", new Placement3D(new Vector3D(200, 300, 40), Vector3D.UnitZ, Vector3D.UnitX));
            floatingDriver.Mount(floatingInput);
            floatingDriven = new Shaft("Floating driven");
            floatingDriven.Mount(floatingOutput);

            assembly.AddShaft(inputShaft);
            assembly.AddShaft(outputShaft);
            assembly.AddShaft(floatingDriver);
            assembly.AddShaft(floatingDriven);
            assembly.AddRelation(input, output);
            assembly.AddRelation(floatingInput, floatingOutput);
            return assembly;
        }

        [Test]
        public void TestSolve_StartsFromAnotherUnconnectedGroupAndKeepsItsOrigin()
        {
            var assembly = CreateTwoGroups(out var floatingDriver, out var floatingDriven);

            Assert.DoesNotThrow(() => assembly.Solve());

            Assert.AreEqual(254.0, floatingDriven.Placement.Origin.X, Tol);
            Assert.AreEqual(300.0, floatingDriven.Placement.Origin.Y, Tol);
            Assert.AreEqual(40.0, floatingDriven.Placement.Origin.Z, Tol);
            Assert.IsNotNull(assembly.Relations[1].Result);
        }

        [Test]
        public void TestSerialization_RoundTripsFloatingGroupAndEmptyShaft()
        {
            var assembly = CreateTwoGroups(out var floatingDriver, out _);
            assembly.AddShaft(new Shaft("Empty shaft", new Placement3D(new Vector3D(-10, 15, 2), Vector3D.UnitZ, Vector3D.UnitX)));
            assembly.Solve();

            var loaded = AssemblySerializer.FromJson(AssemblySerializer.ToJson(assembly));
            Assert.DoesNotThrow(() => loaded.Solve());
            Assert.DoesNotThrow(() => GearAssemblySceneBuilder.Build(loaded));

            var loadedDriver = loaded.Shafts[2];
            Assert.AreEqual(floatingDriver.Id, loadedDriver.Id);
            Assert.AreEqual(200.0, loadedDriver.Placement.Origin.X, Tol);
            Assert.AreEqual(300.0, loadedDriver.Placement.Origin.Y, Tol);
            Assert.AreEqual(40.0, loadedDriver.Placement.Origin.Z, Tol);
            Assert.AreEqual(0, loaded.Shafts[4].Mounts.Count);
            Assert.AreEqual(254.0, loaded.Shafts[3].Placement.Origin.X, Tol);
        }

        [Test]
        public void TestSolve_ClosedUnconnectedLoopStillFailsWithoutASeed()
        {
            var assembly = CreateTwoGroups(out _, out _);
            var first = Gear("Loop A", 20);
            var second = Gear("Loop B", 30);
            var third = Gear("Loop C", 40);
            var firstShaft = new Shaft("Loop shaft A");
            firstShaft.Mount(first);
            var secondShaft = new Shaft("Loop shaft B");
            secondShaft.Mount(second);
            var thirdShaft = new Shaft("Loop shaft C");
            thirdShaft.Mount(third);
            assembly.AddShaft(firstShaft);
            assembly.AddShaft(secondShaft);
            assembly.AddShaft(thirdShaft);
            assembly.AddRelation(first, second);
            assembly.AddRelation(second, third);
            assembly.AddRelation(third, first);

            var error = Assert.Throws<InvalidOperationException>(() => assembly.Solve());
            StringAssert.Contains("Cannot place the driven gear", error.Message);
        }

        [Test]
        public void TestPresenter_CreatesCataloguePartsAndKeepsOutputOnInputConnectedGroup()
        {
            var view = new TestView();
            var presenter = new GearTrainPresenter(view);
            foreach (var part in PartCatalogue.All.Where(part => part.Kind != PartKind.Shaft))
            {
                Assert.IsNotNull(presenter.CreatePart(part), $"Part '{part.Key}' should be creatable.");
            }

            presenter.NewTrain();
            var inputGear = (InvoluteGearComponent)presenter.InputShaft.Mounts[0].Component;
            var connectedOutput = (InvoluteGearComponent)presenter.AddMeshedGear(inputGear, 30, 0.0);
            var outputShaftId = connectedOutput.CarrierShaft.Id;
            var ratio = presenter.Report.OverallRatio.Value;

            var floating = presenter.AddFloatingPart(
                PartCatalogue.Get("gear.spur"),
                new Placement3D(new Vector3D(200, 300, 40), Vector3D.UnitZ, Vector3D.UnitX));
            var floatingInput = (InvoluteGearComponent)floating.Mounts[0].Component;
            var floatingOutput = (InvoluteGearComponent)presenter.AddMeshedGear(floatingInput, 30, 0.0);

            Assert.IsTrue(view.Root.Children.Any(node => node.Text.Contains("(floating)")));
            Assert.AreEqual(outputShaftId, presenter.Report.OutputShaftId);
            Assert.AreEqual(ratio, presenter.Report.OverallRatio.Value, Tol);
            Assert.AreEqual(floatingOutput, presenter.Selected);
            Assert.AreEqual(200.0, floating.Placement.Origin.X, Tol);
        }

        [Test]
        public void TestPresenter_AddPartToShaftUsesPaletteTypeAndTwoMillimetreAxialGap()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewTrain(GearFamily.Helical);
            var shaft = presenter.InputShaft;
            var first = shaft.Mounts[0];

            var added = (InvoluteGearComponent)presenter.AddPartToShaft(PartCatalogue.Get("gear.spur"), shaft);
            first.GetAxialExtent(out _, out var firstEnd);
            shaft.Mounts[1].GetAxialExtent(out var secondStart, out _);

            Assert.IsFalse(added.IsHelical, "The palette item decides the new part type, not the shaft's last gear.");
            Assert.AreEqual(first.Component.Module, added.Module, Tol);
            Assert.AreEqual(first.Component.PressureAngleDeg, added.PressureAngleDeg, Tol);
            Assert.AreEqual(2.0, secondStart - firstEnd, Tol);
        }

        [Test]
        public void TestPresenter_AddPartToShaftRollsBackWhenSolveFails()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewTrain();
            var inputShaft = presenter.InputShaft;
            var inputGear = (InvoluteGearComponent)inputShaft.Mounts[0].Component;
            var previousSelection = presenter.Selected;
            var incompatibleGear = Gear("Incompatible", 24);
            incompatibleGear.Module = 3.0;
            var incompatibleShaft = new Shaft("Incompatible shaft");
            incompatibleShaft.Mount(incompatibleGear);
            presenter.Assembly.AddShaft(incompatibleShaft);
            presenter.Assembly.AddRelation(inputGear, incompatibleGear);

            Assert.Throws<InvalidOperationException>(() =>
                presenter.AddPartToShaft(PartCatalogue.Get("gear.spur"), inputShaft));

            Assert.AreEqual(1, inputShaft.Mounts.Count);
            Assert.AreEqual(previousSelection, presenter.Selected);
        }

        [Test]
        public void TestConnectParts_MeshesFloatingGroupAndReportsItsSpeeds()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewTrain();
            var input = (InvoluteGearComponent)presenter.InputShaft.Mounts[0].Component;
            var floatingRoot = presenter.AddFloatingPart(PartCatalogue.Get("gear.spur"),
                new Placement3D(new Vector3D(200, 300, 40), Vector3D.UnitZ, Vector3D.UnitX));
            var floatingGear = (InvoluteGearComponent)floatingRoot.Mounts[0].Component;
            var floatingOutput = (InvoluteGearComponent)presenter.AddMeshedGear(floatingGear, 30, 0.0);

            foreach (var selected in presenter.SelectedItems.ToList()) presenter.ToggleSelection(selected);
            presenter.ToggleSelection(floatingGear);
            presenter.ToggleSelection(input);
            Assert.IsTrue(presenter.CanConnectSelected);
            presenter.ConnectSelected();

            Assert.AreEqual(2, presenter.Assembly.Relations.Count);
            Assert.AreEqual(floatingOutput.CarrierShaft.Id, presenter.Report.OutputShaftId);
            Assert.AreEqual(-1000.0, presenter.Report.Shafts.Single(row => row.ShaftId == floatingRoot.Id).SpeedRpm.Value, Tol);
            Assert.AreEqual(1000.0 * 20.0 / 30.0,
                presenter.Report.Shafts.Single(row => row.ShaftId == floatingOutput.CarrierShaft.Id).SpeedRpm.Value, Tol);
        }

        [Test]
        public void TestConnectSelected_RejectsJoiningThroughTheWrongFloatingShaft()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewTrain();
            var input = (InvoluteGearComponent)presenter.InputShaft.Mounts[0].Component;
            var floatingRoot = presenter.AddFloatingPart(PartCatalogue.Get("gear.spur"), Placement3D.Identity);
            var floatingGear = (InvoluteGearComponent)floatingRoot.Mounts[0].Component;
            var floatingDriven = (InvoluteGearComponent)presenter.AddMeshedGear(floatingGear, 30, 0.0);

            foreach (var selected in presenter.SelectedItems.ToList()) presenter.ToggleSelection(selected);
            presenter.ToggleSelection(input);
            presenter.ToggleSelection(floatingDriven);

            Assert.IsTrue(presenter.CanConnectSelected);
            var error = Assert.Throws<InvalidOperationException>(() => presenter.ConnectSelected());
            StringAssert.Contains(floatingRoot.Id, error.Message);
            Assert.AreEqual(1, presenter.Assembly.Relations.Count);
        }

        [Test]
        public void TestConnectParts_AddsMatchingBeltsAndChains()
        {
            var beltPresenter = new GearTrainPresenter(new TestView());
            var profile = PartCatalogue.All.First(part => part.Kind == PartKind.TimingPulley).BeltProfile;
            var driverPulley = beltPresenter.NewPulley(profile);
            var floatingPulleyShaft = beltPresenter.AddFloatingPart(
                PartCatalogue.All.First(part => part.Kind == PartKind.TimingPulley &&
                                                part.BeltProfile.DisplayName == profile.DisplayName),
                new Placement3D(new Vector3D(250, 0, 0), Vector3D.UnitZ, Vector3D.UnitX));
            var drivenPulley = (TimingPulleyComponent)floatingPulleyShaft.Mounts[0].Component;
            beltPresenter.ConnectParts(driverPulley, drivenPulley);
            Assert.AreEqual(1, beltPresenter.Assembly.Belts.Count);
            Assert.IsTrue(beltPresenter.Report.Shafts.All(row => row.SpeedRpm.HasValue));

            var chainPresenter = new GearTrainPresenter(new TestView());
            var driverSprocket = chainPresenter.NewSprocket(ChainSeries.B08);
            var floatingSprocketShaft = chainPresenter.AddFloatingPart(
                PartCatalogue.All.First(part => part.Kind == PartKind.Sprocket && part.ChainSeries == ChainSeries.B08),
                new Placement3D(new Vector3D(250, 0, 0), Vector3D.UnitZ, Vector3D.UnitX));
            var drivenSprocket = (SprocketComponent)floatingSprocketShaft.Mounts[0].Component;
            chainPresenter.ConnectParts(driverSprocket, drivenSprocket);
            Assert.AreEqual(1, chainPresenter.Assembly.Chains.Count);
            Assert.IsTrue(chainPresenter.Report.Shafts.All(row => row.SpeedRpm.HasValue));
        }

        [Test]
        public void TestShaftNodeProperties_TranslateFloatingGroupFromItsFirstShaft()
        {
            var view = new TestView();
            var presenter = new GearTrainPresenter(view);
            presenter.NewTrain();
            var floatingRoot = presenter.AddFloatingPart(PartCatalogue.Get("gear.spur"),
                new Placement3D(new Vector3D(200, 300, 40), Vector3D.UnitZ, Vector3D.UnitX));
            var floatingGear = (InvoluteGearComponent)floatingRoot.Mounts[0].Component;
            var floatingOutput = (InvoluteGearComponent)presenter.AddMeshedGear(floatingGear, 30, 0.0);
            var rootProperties = new ShaftNodeProperties(presenter, floatingRoot);
            var drivenProperties = new ShaftNodeProperties(presenter, floatingOutput.CarrierShaft);

            Assert.IsTrue(rootProperties.FloatingPositionEditable);
            Assert.IsFalse(drivenProperties.FloatingPositionEditable);
            rootProperties.OriginX = 400.0;
            presenter.Refresh();

            Assert.AreEqual(400.0, floatingRoot.Placement.Origin.X, Tol);
            Assert.AreEqual(450.0, floatingOutput.CarrierShaft.Placement.Origin.X, Tol);
            Assert.Throws<InvalidOperationException>(() => drivenProperties.OriginX = 600.0);
        }

        private sealed class TestView : IGearTrainView
        {
            public double InputSpeedRpm => 1000.0;
            public TrainTreeNode Root { get; private set; }

            public void ShowTree(TrainTreeNode root, object selectedTag) { Root = root; }
            public void ShowSelection(object selectedTag) { }
            public void ShowProperties(object properties) { }
            public void ShowScene(AssemblyScene scene, System.Collections.Generic.IReadOnlyCollection<object> selectedItems,
                System.Collections.Generic.ISet<GearComponent> hiddenGears) { }
            public void ShowReport(GearTrainReport report) { }
            public void ShowAnalysis(PowerFlowReport analysis) { }
            public void ShowInputSpeed(double inputSpeedRpm) { }
            public void ShowMessage(string message, bool isError) { }
        }
    }
}
