using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Bolsover.Gears.Gui.DragDrop;
using Bolsover.Gears.Gui;
using Bolsover.Gears.Gui.Views;
using NUnit.Framework;

namespace UnitTests
{
    [TestFixture]
    public class TestPartPaletteControl
    {
        [Test]
        public void TestPalette_ContainsAllGroupsAndProfileSpecificIcons()
        {
            using (var palette = new PartPaletteControl())
            {
                CollectionAssert.AreEqual(new[]
                {
                    "Shaft", "Spur and Helical", "Bevel", "Worm", "Cycloidal", "Timing pulley", "Sprocket", "Mating parts"
                }, palette.GroupNames);
                Assert.AreEqual(PartCatalogue.All.Count, palette.AvailableParts.Count);

                var fixedIconCount = PartCatalogue.All.Count(part => part.Kind != PartKind.TimingPulley && part.Kind != PartKind.Sprocket);
                var pulleyFamilyCount = PartCatalogue.All.Where(part => part.Kind == PartKind.TimingPulley)
                    .Select(part => part.BeltProfile.Family).Distinct().Count();
                Assert.AreEqual(fixedIconCount + pulleyFamilyCount + 1, palette.PartButtonCount,
                    "Each belt family and the roller-chain group should have one icon with a profile selector.");
            }
        }

        [Test]
        public void TestPartIconFactory_CreatesRequestedDpiSizes()
        {
            using (Image small = PartIconFactory.Create(PartCatalogue.Get("gear.spur"), 24))
            using (Image large = PartIconFactory.Create(PartCatalogue.Get("gear.helical"), 64))
            {
                Assert.AreEqual(24, small.Width);
                Assert.AreEqual(24, small.Height);
                Assert.AreEqual(64, large.Width);
                Assert.AreEqual(64, large.Height);
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestGearTrainForm_ContainsPaletteSplitAndViewportToolbar()
        {
            using (var form = new GearTrainForm())
            {
                var controls = Descendants(form).ToList();
                var palette = controls.OfType<PartPaletteControl>().Single();
                var split = controls.OfType<SplitContainer>().Single(container => container.Panel1.Controls.Contains(palette));
                Assert.IsTrue(Descendants(split.Panel2).Any(control => control.GetType().Name == "ElementHost"));

                var toolbar = controls.OfType<ToolStrip>().Single(strip =>
                    strip.Items.OfType<ToolStripButton>().Any(button => button.Text == "Fit") &&
                    strip.Items.OfType<ToolStripButton>().Any(button => button.Text == "Animate"));
                CollectionAssert.IsSubsetOf(new[] { "Fit", "Parts", "Wireframe", "Shafts", "Animate" },
                    toolbar.Items.OfType<ToolStripButton>().Select(button => button.Text).ToArray());
            }
        }

        [Test]
        [Apartment(ApartmentState.STA)]
        public void TestGearTrainForm_RestoresWireframeAndAnimationAfterCancelledDrag()
        {
            using (var form = new GearTrainForm())
            {
                var wireframe = GetField<ToolStripMenuItem>(form, "_btnWireframe");
                var animate = GetField<ToolStripMenuItem>(form, "_btnAnimate");
                var viewport = GetField<HelixAssemblyViewport>(form, "_viewport");
                var shaftCount = form.Presenter.Assembly.Shafts.Count;
                var relationCount = form.Presenter.Assembly.Relations.Count;
                wireframe.Checked = true;
                animate.Checked = true;

                viewport.BeginDrag("gear.spur");
                Assert.IsFalse(wireframe.Checked);
                Assert.IsFalse(animate.Checked);

                viewport.CompleteDrag();
                Assert.IsTrue(wireframe.Checked);
                Assert.IsTrue(animate.Checked);
                Assert.AreEqual(shaftCount, form.Presenter.Assembly.Shafts.Count);
                Assert.AreEqual(relationCount, form.Presenter.Assembly.Relations.Count);
            }
        }

        private static T GetField<T>(object instance, string name)
        {
            return (T)typeof(GearTrainForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);
        }

        private static IEnumerable<Control> Descendants(Control root)
        {
            yield return root;
            foreach (Control child in root.Controls)
            {
                foreach (var descendant in Descendants(child)) yield return descendant;
            }
        }
    }
}
