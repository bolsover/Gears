using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Gui.DragDrop;
using Bolsover.Gears.Gui.Presenters;
using Bolsover.Gears.Gui.Views;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class TestPartDropController
    {
        private static GearTrainPresenter CreatePresenter()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewTrain();
            return presenter;
        }

        private static DropOption Option(IReadOnlyList<DropOption> options, DropAction action)
        {
            return options.Single(option => option.Action == action);
        }

        [Test]
        public void TestDropLocation_UsesWorldPlaneAndCameraFacingFallback()
        {
            var worldPlane = DropLocation.FromRay(
                new Vector3D(0, 0, 10), new Vector3D(1, 1, -1), Vector3D.Zero, Vector3D.UnitX);
            Assert.AreEqual(10.0, worldPlane.FloatingPlacement.Origin.X, 1e-6);
            Assert.AreEqual(10.0, worldPlane.FloatingPlacement.Origin.Y, 1e-6);
            Assert.AreEqual(0.0, worldPlane.FloatingPlacement.Origin.Z, 1e-6);

            var cameraPlane = DropLocation.FromRay(
                new Vector3D(0, 0, 10), Vector3D.UnitX, new Vector3D(20, 0, 10), Vector3D.UnitX);
            Assert.AreEqual(20.0, cameraPlane.FloatingPlacement.Origin.X, 1e-6);
            Assert.AreEqual(0.0, cameraPlane.FloatingPlacement.Origin.Y, 1e-6);
            Assert.AreEqual(10.0, cameraPlane.FloatingPlacement.Origin.Z, 1e-6);
        }

        [Test]
        public void TestDropLocation_MeshAngleUsesTargetShaftFrame()
        {
            var location = DropLocation.FromRay(
                new Vector3D(0, 10, 10), new Vector3D(0, 0, -1), Vector3D.Zero, Vector3D.UnitZ,
                Placement3D.Identity);

            Assert.IsNull(location.FloatingPlacement);
            Assert.AreEqual(90.0, location.CentreLineAngleDeg.Value, 1e-6);
        }

        [Test]
        public void TestOptions_EmptyAndShaftTargetsExplainStandaloneRestrictions()
        {
            var presenter = CreatePresenter();
            var controller = new PartDropController(presenter);
            var rack = PartCatalogue.Get("gear.rack");
            var wormWheel = PartCatalogue.Get("gear.worm-wheel");
            var shaft = PartCatalogue.Get("shaft");

            Assert.IsTrue(Option(controller.GetOptions(PartCatalogue.Get("gear.spur"), null), DropAction.Float).Enabled);
            var rackFloat = Option(controller.GetOptions(rack, null), DropAction.Float);
            Assert.IsFalse(rackFloat.Enabled);
            StringAssert.Contains("needs a compatible mate", rackFloat.Reason);
            Assert.IsFalse(Option(controller.GetOptions(wormWheel, null), DropAction.Float).Enabled);

            var shaftOptions = controller.GetOptions(shaft, presenter.InputShaft);
            Assert.IsFalse(Option(shaftOptions, DropAction.MountOnShaft).Enabled);
            StringAssert.Contains("only be dropped into empty space", Option(shaftOptions, DropAction.MountOnShaft).Reason);

            var rackMount = Option(controller.GetOptions(rack, presenter.InputShaft), DropAction.MountOnShaft);
            Assert.IsFalse(rackMount.Enabled);
            StringAssert.Contains("needs a compatible mate", rackMount.Reason);
        }

        [Test]
        public void TestOptions_GearTargetEnablesOnlyCompatibleMeshAndMountActions()
        {
            var presenter = CreatePresenter();
            var controller = new PartDropController(presenter);
            var gear = presenter.InputShaft.Mounts[0].Component;
            var spur = controller.GetOptions(PartCatalogue.Get("gear.spur"), gear);
            var helical = controller.GetOptions(PartCatalogue.Get("gear.helical"), gear);
            var rack = controller.GetOptions(PartCatalogue.Get("gear.rack"), gear);

            Assert.IsTrue(Option(spur, DropAction.Mesh).Enabled);
            Assert.IsTrue(Option(spur, DropAction.MountOnShaft).Enabled);
            Assert.IsFalse(Option(spur, DropAction.Belt).Enabled);
            Assert.IsFalse(Option(spur, DropAction.Chain).Enabled);
            Assert.IsFalse(Option(helical, DropAction.Mesh).Enabled);
            Assert.IsTrue(Option(rack, DropAction.Mesh).Enabled);
            Assert.IsFalse(Option(rack, DropAction.MountOnShaft).Enabled);
        }

        [Test]
        public void TestOptions_BeltsAndChainsRequireMatchingProfiles()
        {
            var presenter = new GearTrainPresenter(new TestView());
            var controller = new PartDropController(presenter);
            var profile = TimingBeltProfiles.All[0];
            var pulley = presenter.NewPulley(profile);
            var matchingPulley = PartCatalogue.All.Single(part => part.Kind == PartKind.TimingPulley &&
                                                                  part.BeltProfile.DisplayName == profile.DisplayName);
            var otherPulley = PartCatalogue.All.First(part => part.Kind == PartKind.TimingPulley &&
                                                              part.BeltProfile.DisplayName != profile.DisplayName);

            Assert.IsTrue(Option(controller.GetOptions(matchingPulley, pulley), DropAction.Belt).Enabled);
            Assert.IsFalse(Option(controller.GetOptions(otherPulley, pulley), DropAction.Belt).Enabled);
            presenter.AddBeltedPulley(pulley);
            var belt = presenter.Assembly.Belts.Last();
            Assert.IsFalse(Option(controller.GetOptions(matchingPulley, belt), DropAction.None).Enabled);

            var sprocket = presenter.NewSprocket(ChainSeries.B08);
            var matchingSprocket = PartCatalogue.All.Single(part => part.Kind == PartKind.Sprocket &&
                                                                    part.ChainSeries == ChainSeries.B08);
            var otherSprocket = PartCatalogue.All.First(part => part.Kind == PartKind.Sprocket &&
                                                                part.ChainSeries != ChainSeries.B08);

            Assert.IsTrue(Option(controller.GetOptions(matchingSprocket, sprocket), DropAction.Chain).Enabled);
            Assert.IsFalse(Option(controller.GetOptions(otherSprocket, sprocket), DropAction.Chain).Enabled);
            presenter.AddChainedSprocket(sprocket);
            var chain = presenter.Assembly.Chains.Last();
            Assert.IsFalse(Option(controller.GetOptions(matchingSprocket, chain), DropAction.None).Enabled);
        }

        [Test]
        public void TestOptions_PlanetaryStageDisablesDropsWithAReason()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewPlanetary();
            var controller = new PartDropController(presenter);

            var option = Option(controller.GetOptions(PartCatalogue.Get("gear.spur"), null), DropAction.Float);

            Assert.IsFalse(option.Enabled);
            StringAssert.Contains("planetary stage", option.Reason);
        }

        [Test]
        public void TestExecute_FloatingMeshBeltAndChainDropsUseLocationAngle()
        {
            var presenter = CreatePresenter();
            var controller = new PartDropController(presenter);
            var placement = new Placement3D(new Vector3D(100, 200, 30), Vector3D.UnitZ, Vector3D.UnitX);
            controller.Execute(PartCatalogue.Get("gear.spur"), null, DropAction.Float, new DropLocation(placement));
            Assert.AreEqual(100.0, presenter.Assembly.Shafts[1].Placement.Origin.X, 1e-6);

            controller.Execute(PartCatalogue.Get("gear.helical"), presenter.InputShaft, DropAction.MountOnShaft, null);
            Assert.IsTrue(((InvoluteGearComponent)presenter.InputShaft.Mounts[1].Component).IsHelical);

            var target = presenter.InputShaft.Mounts[0].Component;
            controller.Execute(PartCatalogue.Get("gear.spur"), target, DropAction.Mesh, new DropLocation(centreLineAngleDeg: 90.0));
            Assert.AreEqual(90.0, presenter.Assembly.Relations.Last().CentreLineAngleDeg, 1e-6);

            var pulleyPresenter = new GearTrainPresenter(new TestView());
            var pulleyController = new PartDropController(pulleyPresenter);
            var profile = TimingBeltProfiles.All[0];
            var pulley = pulleyPresenter.NewPulley(profile);
            var pulleyPart = PartCatalogue.All.Single(part => part.Kind == PartKind.TimingPulley &&
                                                              part.BeltProfile.DisplayName == profile.DisplayName);
            pulleyController.Execute(pulleyPart, pulley, DropAction.Belt, new DropLocation(centreLineAngleDeg: 120.0));
            Assert.AreEqual(120.0, pulleyPresenter.Assembly.Belts[0].CentreLineAngleDeg, 1e-6);

            var chainPresenter = new GearTrainPresenter(new TestView());
            var chainController = new PartDropController(chainPresenter);
            var sprocket = chainPresenter.NewSprocket(ChainSeries.B08);
            var sprocketPart = PartCatalogue.All.Single(part => part.Kind == PartKind.Sprocket &&
                                                                part.ChainSeries == ChainSeries.B08);
            chainController.Execute(sprocketPart, sprocket, DropAction.Chain, new DropLocation(centreLineAngleDeg: 45.0));
            Assert.AreEqual(45.0, chainPresenter.Assembly.Chains[0].CentreLineAngleDeg, 1e-6);
        }

        private sealed class TestView : IGearTrainView
        {
            public double InputSpeedRpm => 1000.0;

            public void ShowTree(TrainTreeNode root, object selectedTag) { }
            public void ShowSelection(object selectedTag) { }
            public void ShowProperties(object properties) { }
            public void ShowScene(AssemblyScene scene, IReadOnlyCollection<object> selectedItems, ISet<GearComponent> hiddenGears) { }
            public void ShowReport(GearTrainReport report) { }
            public void ShowAnalysis(PowerFlowReport analysis) { }
            public void ShowInputSpeed(double inputSpeedRpm) { }
            public void ShowMessage(string message, bool isError) { }
        }
    }
}
