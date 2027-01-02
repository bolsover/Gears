using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Bolsover.Gears.Gui;
using Bolsover.Gears.Gui.Presenters;
using Bolsover.Gears.Gui.Views;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class TestWorkspaceContextMenu
    {
        private sealed class TestView : IGearTrainView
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

            public void ShowScene(AssemblyScene scene, IReadOnlyCollection<object> selectedItems, ISet<GearComponent> hiddenGears)
            {
            }

            public void ShowReport(GearTrainReport report)
            {
            }

            public void ShowAnalysis(Bolsover.Gears.Model.Analysis.PowerFlowReport analysis)
            {
            }

            public void ShowInputSpeed(double inputSpeedRpm)
            {
            }

            public void ShowMessage(string message, bool isError)
            {
            }
        }

        private sealed class TestableGearScene2DControl : GearScene2DControl
        {
            public void RaiseMouseUp(MouseEventArgs e) => base.OnMouseUp(e);
        }

        private static GearTrainPresenter CreatePresenter()
        {
            var presenter = new GearTrainPresenter(new TestView());
            presenter.NewTrain();
            return presenter;
        }

        private static ContextMenuStrip CreateMenu(GearTrainForm form, object clickedItem)
        {
            var method = typeof(GearTrainForm).GetMethod("CreateWorkspaceContextMenu", BindingFlags.Instance | BindingFlags.NonPublic);
            return (ContextMenuStrip)method.Invoke(form, new[] { clickedItem });
        }

        [TestCase(MeshType.Parallel, "Add meshed gear")]
        [TestCase(MeshType.Rack, "Add rack")]
        [TestCase(MeshType.CrossedHelical, "Add crossed helical gear")]
        public void TestInvoluteMateOptions_ExecuteTheOfferedMate(MeshType expected, string caption)
        {
            var presenter = CreatePresenter();
            var gear = (InvoluteGearComponent)presenter.Selected;
            var option = MateOption.For(gear).Single(candidate => candidate.Caption == caption);

            option.Action(presenter, gear);

            Assert.AreEqual(expected, presenter.Assembly.Relations.Last().MeshType);
        }

        [TestCase("bevel", MeshType.Bevel)]
        [TestCase("hypoid", MeshType.Hypoid)]
        [TestCase("cycloidal", MeshType.Cycloidal)]
        [TestCase("worm", MeshType.Worm)]
        public void TestSpecializedMateOptions_ExecuteTheOfferedMate(string kind, MeshType expected)
        {
            var presenter = CreatePresenter();
            GearComponent gear;
            switch (kind)
            {
                case "bevel":
                    gear = new BevelGearComponent("bevel");
                    break;
                case "hypoid":
                    gear = new HypoidGearComponent("hypoid") { OffsetMm = 25.0 };
                    break;
                case "cycloidal":
                    gear = new CycloidalGearComponent("cycloidal");
                    break;
                default:
                    gear = new WormComponent("worm");
                    break;
            }

            presenter.Assembly.Shafts[0].Mount(gear, 40.0);
            var option = MateOption.For(gear).Single();

            option.Action(presenter, gear);

            Assert.AreEqual(expected, presenter.Assembly.Relations.Last().MeshType);
        }

        [Test]
        public void TestMateOptions_OmitUnsupportedAndIncompatibleChoices()
        {
            Assert.IsEmpty(MateOption.For(new RackComponent("rack")));
            Assert.IsEmpty(MateOption.For(new WormWheelComponent("wheel")));

            var internalGearOptions = MateOption.For(new InvoluteGearComponent("internal") { IsInternal = true });
            CollectionAssert.AreEqual(new[] { "Add meshed gear" }, internalGearOptions.Select(option => option.Caption));

            var herringboneOptions = MateOption.For(new InvoluteGearComponent("herringbone") { IsHerringbone = true });
            CollectionAssert.AreEqual(new[] { "Add meshed gear", "Add rack" }, herringboneOptions.Select(option => option.Caption));
        }

        [Test]
        public void TestPulleyAndSprocketMateOptions_CreateBeltAndChain()
        {
            var pulleyPresenter = CreatePresenter();
            var pulley = pulleyPresenter.NewPulley(TimingBeltProfiles.All[0]);
            MateOption.For(pulley).Single().Action(pulleyPresenter, pulley);
            Assert.AreEqual(1, pulleyPresenter.Assembly.Belts.Count);
            Assert.AreSame(pulley, pulleyPresenter.Assembly.Belts[0].Driver);
            Assert.AreEqual(2, pulleyPresenter.Assembly.Shafts.Count);

            var sprocketPresenter = CreatePresenter();
            var sprocket = sprocketPresenter.NewSprocket(ChainSeries.B08);
            MateOption.For(sprocket).Single().Action(sprocketPresenter, sprocket);
            Assert.AreEqual(1, sprocketPresenter.Assembly.Chains.Count);
            Assert.AreSame(sprocket, sprocketPresenter.Assembly.Chains[0].Driver);
            Assert.AreEqual(2, sprocketPresenter.Assembly.Shafts.Count);
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestFormContextMenu_OffersAndExecutesGearMates()
        {
            using (var form = new GearTrainForm())
            {
                form.Presenter.NewTrain();
                var gear = (GearComponent)form.Presenter.Selected;
                using (var menu = CreateMenu(form, gear))
                {
                    CollectionAssert.AreEqual(new[]
                    {
                        "Delete selected part", "Add meshed gear", "Add rack", "Add crossed helical gear"
                    }, menu.Items.OfType<ToolStripMenuItem>().Select(item => item.Text));

                    menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "Add meshed gear").PerformClick();
                }

                Assert.AreEqual(1, form.Presenter.Assembly.Relations.Count);
                Assert.AreEqual(MeshType.Parallel, form.Presenter.Assembly.Relations[0].MeshType);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestFormContextMenu_DeletesAllSelectedPartsFromEmptySpace()
        {
            using (var form = new GearTrainForm())
            {
                form.Presenter.NewTrain();
                var driver = (GearComponent)form.Presenter.Selected;
                var driven = form.Presenter.AddMeshedGear(driver);
                form.Presenter.Select(driver);
                form.Presenter.ToggleSelection(driven);

                using (var menu = CreateMenu(form, null))
                {
                    var delete = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "Delete selected parts");
                    Assert.AreEqual("Delete selected parts", delete.Text);
                    Assert.IsTrue(delete.Enabled);
                    delete.PerformClick();
                }

                Assert.AreEqual(1, form.Presenter.Assembly.Shafts.Count, "The empty input shaft is retained.");
                Assert.AreEqual(0, form.Presenter.Assembly.Components.Count());
                Assert.AreEqual(0, form.Presenter.Assembly.Relations.Count);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestFormContextMenu_DeletesSelectedShaftAndItsBranch()
        {
            using (var form = new GearTrainForm())
            {
                form.Presenter.NewTrain();
                var driver = (GearComponent)form.Presenter.Selected;
                form.Presenter.AddMeshedGear(driver);
                var drivenShaft = form.Presenter.Assembly.Shafts[1];

                using (var menu = CreateMenu(form, drivenShaft))
                {
                    var delete = menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == "Delete selected part");
                    Assert.IsTrue(delete.Enabled);
                    delete.PerformClick();
                }

                Assert.AreEqual(1, form.Presenter.Assembly.Shafts.Count);
                Assert.AreEqual(1, form.Presenter.Assembly.Components.Count());
                Assert.AreEqual(0, form.Presenter.Assembly.Relations.Count);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestFormContextMenu_DisablesEditingForPlanetaryStage()
        {
            using (var form = new GearTrainForm())
            {
                form.Presenter.NewPlanetary();
                using (var menu = CreateMenu(form, form.Presenter.Selected))
                {
                    Assert.IsTrue(menu.Items.OfType<ToolStripMenuItem>().All(item => !item.Enabled));
                }
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestGearScene2DControl_RaisesContextMenuRequestedOnRightClick()
        {
            using (var control = new TestableGearScene2DControl())
            {
                var invoked = false;
                control.ContextMenuRequested += item =>
                {
                    invoked = true;
                    Assert.IsNull(item, "An empty view raises the menu request with no picked item.");
                };

                control.RaiseMouseUp(new MouseEventArgs(MouseButtons.Right, 1, 100, 100, 0));

                Assert.IsTrue(invoked);
            }
        }
    }
}