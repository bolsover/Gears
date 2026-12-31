using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bolsover.Gears.Calculator;
using Bolsover.Gears.Calculator.Alibre;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Gui.Presenters;
using Bolsover.Gears.Gui.Views;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    /// <summary>Classical and GT synchronous-belt profiles: dimensions, groove geometry, rendering, export plans and editing.</summary>
    [TestFixture]
    public class TestTimingBeltTypes
    {
        private sealed class FakeView : IGearTrainView
        {
            public double InputSpeedRpm => 1000.0;
            public void ShowTree(TrainTreeNode root, object selectedTag) { }
            public void ShowSelection(object selectedTag) { }
            public void ShowProperties(object properties) { }
            public void ShowScene(AssemblyScene scene, IReadOnlyCollection<object> selectedItems, ISet<GearComponent> hiddenGears) { }
            public void ShowReport(GearTrainReport report) { }
            public void ShowAnalysis(Bolsover.Gears.Model.Analysis.PowerFlowReport analysis) { }
            public void ShowInputSpeed(double inputSpeedRpm) { }
            public void ShowMessage(string message, bool isError) { }
        }

        private static TimingPulleyComponent Pulley(TimingBeltProfile profile, int teeth = 30, bool flanges = false, string id = "P")
        {
            var pulley = profile.CreatePulley(id);
            pulley.Teeth = teeth;
            pulley.HasFlanges = flanges;
            return pulley;
        }

        private static double Radius(GearPoint point) => Math.Sqrt(point.X * point.X + point.Y * point.Y);

        private static double Volume(GearMesh3DBuilder.Mesh3D mesh)
        {
            var volume = 0.0;
            for (var i = 0; i + 2 < mesh.TriangleIndices.Count; i += 3)
            {
                var a = mesh.Vertices[mesh.TriangleIndices[i]];
                var b = mesh.Vertices[mesh.TriangleIndices[i + 1]];
                var c = mesh.Vertices[mesh.TriangleIndices[i + 2]];
                volume += (a.X * (b.Y * c.Z - b.Z * c.Y) - a.Y * (b.X * c.Z - b.Z * c.X) + a.Z * (b.X * c.Y - b.Y * c.X)) / 6.0;
            }

            return volume;
        }

        [Test]
        public void TestCatalogue_ContainsHtdClassicalAndGtFamilies()
        {
            Assert.AreEqual(13, TimingBeltProfiles.All.Count);
            CollectionAssert.AreEqual(new[] { "HTD", "Classical", "GT" }, TimingBeltProfiles.Families);
            CollectionAssert.AreEqual(new[] { 2.032, 5.080, 9.525, 12.700, 22.225, 31.750 },
                TrapezoidalBeltProfile.Profiles.Select(profile => profile.Pitch).ToArray());
            CollectionAssert.AreEqual(new[] { "2MR", "3MR", "5MR" }, GtBeltProfile.Profiles.Select(profile => profile.Name).ToArray());
            Assert.AreEqual("Classical XL", TimingBeltProfiles.Find("Classical", "XL").DisplayName);
            Assert.AreEqual("GT 5MR", TimingBeltProfiles.Find("GT 5MR").DisplayName);
        }

        [TestCase("MXL", 10, 6.47, 5.96)]
        [TestCase("XL", 10, 16.17, 15.67)]
        [TestCase("L", 10, 30.32, 29.56)]
        [TestCase("H", 10, 40.43, 39.08)]
        [TestCase("XH", 18, 127.34, 124.54)]
        [TestCase("XXH", 18, 181.91, 178.87)]
        public void TestClassicalPulley_DiametersMatchRoymechTable(string name, int teeth, double pitchDiameter, double outsideDiameter)
        {
            var pulley = Pulley(TimingBeltProfiles.Find("Classical", name), teeth);

            Assert.AreEqual(pitchDiameter, pulley.PitchDiameter, 0.02, "pitch diameter");
            Assert.AreEqual(outsideDiameter, pulley.OutsideDiameter, 0.02, "outside diameter");
            Assert.AreEqual(pulley.OutsideDiameter - 2.0 * pulley.BeltProfile.ToothHeight, pulley.RootDiameter, 1e-9);
        }

        [Test]
        public void TestGrooveProfiles_AreContinuousSymmetricAndTangent()
        {
            foreach (var profile in TimingBeltProfiles.All)
            {
                var groove = profile.Groove;
                Assert.AreEqual(0.0, groove.HalfPoints[0].X, 1e-12, profile.DisplayName + " starts on the groove axis");
                Assert.AreEqual(0.0, groove.HalfPoints[0].Y, 1e-12, profile.DisplayName + " starts at the groove bottom");
                Assert.AreEqual(profile.ToothHeight, groove.HalfPoints[groove.HalfPoints.Count - 1].Y, 1e-9, profile.DisplayName + " reaches the groove depth");

                for (var i = 0; i + 1 < groove.HalfSections.Count; i++)
                {
                    var first = groove.HalfSections[i].Points;
                    var second = groove.HalfSections[i + 1].Points;
                    Assert.AreEqual(first[first.Count - 1].X, second[0].X, 1e-12, profile.DisplayName + " section join X");
                    Assert.AreEqual(first[first.Count - 1].Y, second[0].Y, 1e-12, profile.DisplayName + " section join Y");

                    var incoming = first[first.Count - 1] - first[first.Count - 2];
                    var outgoing = second[1] - second[0];
                    var cosine = (incoming.X * outgoing.X + incoming.Y * outgoing.Y)
                                 / (Math.Sqrt(incoming.X * incoming.X + incoming.Y * incoming.Y) * Math.Sqrt(outgoing.X * outgoing.X + outgoing.Y * outgoing.Y));
                    Assert.Greater(cosine, 0.97, profile.DisplayName + " sections meet without a sharp corner");
                }

                foreach (var point in groove.HalfPoints)
                {
                    Assert.IsTrue(groove.FullPoints.Any(other => Math.Abs(point.X - other.X) < 1e-9 && Math.Abs(point.Y - other.Y) < 1e-9),
                        profile.DisplayName + " contains the right half point");
                    Assert.IsTrue(groove.FullPoints.Any(other => Math.Abs(point.X + other.X) < 1e-9 && Math.Abs(point.Y - other.Y) < 1e-9),
                        profile.DisplayName + " mirrors the half groove");
                }
            }
        }

        [Test]
        public void TestPulleyOutlinesAndMeshes_BuildForEveryProfile()
        {
            foreach (var profile in TimingBeltProfiles.All)
            {
                var pulley = Pulley(profile);
                var outline = pulley.BuildOutline();
                var outside = pulley.OutsideDiameter / 2.0;
                var root = pulley.RootDiameter / 2.0;
                Assert.Greater(SolidMeshBuilder.SignedArea(outline), 0.0, profile.DisplayName + " outline winding");
                Assert.AreEqual(outside, outline.Max(Radius), 1e-8, profile.DisplayName + " outside radius");
                Assert.AreEqual(root, outline.Min(Radius), 1e-8, profile.DisplayName + " root radius");
                Assert.AreEqual(0, outline.Count % pulley.Teeth, profile.DisplayName + " outline repeats by groove");

                foreach (var variant in new[] { "solid", "bored", "flanged" })
                {
                    pulley = Pulley(profile, flanges: variant == "flanged");
                    if (variant == "bored") pulley.BoreDiameter = 4.0;
                    var mesh = pulley.BuildGeometry().Mesh;
                    Assert.Greater(mesh.TriangleIndices.Count, 0, profile.DisplayName + " " + variant + " mesh triangles");
                    Assert.Greater(Volume(mesh), 0.0, profile.DisplayName + " " + variant + " mesh volume");
                }

                var boredHub = Pulley(profile);
                boredHub.BoreDiameter = 4.0;
                boredHub.HubDiameter = 8.0;
                boredHub.HubLength = 3.0;
                Assert.Greater(Volume(boredHub.BuildGeometry().Mesh), 0.0, profile.DisplayName + " bored hub mesh volume");
            }
        }

        [Test]
        public void TestPulleyAndBeltSketches_AreClosedAndUseProfilePartNames()
        {
            foreach (var profile in TimingBeltProfiles.All)
            {
                var driver = Pulley(profile, 30, true, "A");
                var driven = Pulley(profile, 40, true, "B");
                var pulleySketch = PulleySketchBuilder.Build(driver);
                Assert.IsTrue(pulleySketch.Tooth.IsClosed(), profile.DisplayName + " pulley cell");
                Assert.IsTrue(pulleySketch.IsFlangeClosed(), profile.DisplayName + " flange");
                Assert.IsTrue(pulleySketch.Tooth.PartName.StartsWith(profile.PartPrefix + "Pulley_" + profile.Name + "_", StringComparison.Ordinal), profile.DisplayName + " pulley name");

                var assembly = new GearAssembly();
                var driverShaft = new Shaft("S1");
                driverShaft.Mount(driver);
                var drivenShaft = new Shaft("S2");
                drivenShaft.Mount(driven);
                assembly.AddShaft(driverShaft);
                assembly.AddShaft(drivenShaft);
                var centreDistance = (driver.FlangeDiameter + driven.FlangeDiameter) / 2.0 + 100.0;
                var belt = assembly.AddBelt(new TimingBelt("B1", driver, driven, centreDistance));
                var beltSketch = BeltSketchBuilder.Build(belt);
                Assert.IsTrue(beltSketch.IsClosed(), profile.DisplayName + " belt loops");
                Assert.IsTrue(beltSketch.PartName.StartsWith(profile.PartPrefix + "Belt_" + profile.Name + "_", StringComparison.Ordinal), profile.DisplayName + " belt name");
            }
        }

        [TestCase("Classical", "XL", "Classical", "L")]
        [TestCase("Classical", "XL", "GT", "2MR")]
        public void TestTimingBelt_RejectsPulleysWithDifferentProfiles(string driverFamily, string driverName,
            string drivenFamily, string drivenName)
        {
            var driver = Pulley(TimingBeltProfiles.Find(driverFamily, driverName));
            var driven = Pulley(TimingBeltProfiles.Find(drivenFamily, drivenName));
            var belt = new TimingBelt("B1", driver, driven, 100.0);

            Assert.Throws<InvalidOperationException>(belt.Validate);
        }

        [Test]
        [TestCase("Classical", "XL")]
        [TestCase("GT", "5MR")]
        public void TestAssemblySerializer_RoundTripsNewProfilesAndRejectsUnknownProfile(string family, string name)
        {
            var profile = TimingBeltProfiles.Find(family, name);
            var driver = Pulley(profile, id: "A");
            var driven = Pulley(profile, 40, id: "B");
            var assembly = new GearAssembly();
            var driverShaft = new Shaft("S1");
            driverShaft.Mount(driver);
            var drivenShaft = new Shaft("S2");
            drivenShaft.Mount(driven);
            assembly.AddShaft(driverShaft);
            assembly.AddShaft(drivenShaft);
            assembly.AddBelt(new TimingBelt("B1", driver, driven, 100.0));

            var json = AssemblySerializer.ToJson(assembly);
            var loaded = AssemblySerializer.FromJson(json);
            var copy = loaded.Components.OfType<TimingPulleyComponent>().Single(pulley => pulley.Teeth == 30);
            Assert.AreEqual(profile.DisplayName, copy.BeltProfile.DisplayName);
            Assert.AreEqual(30, copy.Teeth);
            Assert.AreEqual(1, loaded.Belts.Count);
            Assert.AreEqual(profile.DisplayName, loaded.Belts[0].BeltProfile.DisplayName);
            Assert.Throws<InvalidDataException>(() => AssemblySerializer.FromJson(json.Replace(profile.DisplayName, profile.Family + " unknown")));
        }

        [Test]
        public void TestPresenter_CreatesAndEditsClassicalAndGtPulleys()
        {
            var presenter = new GearTrainPresenter(new FakeView());
            var pulley = presenter.NewPulley(TimingBeltProfiles.Find("Classical", "XL"), 24);
            Assert.AreEqual("Classical XL", pulley.BeltProfile.DisplayName);

            var mount = presenter.Assembly.FindMount(pulley, out var shaft);
            var properties = new TimingPulleyNodeProperties(presenter, pulley, mount, null);
            properties.Profile = "L";
            Assert.AreEqual("Classical L", pulley.BeltProfile.DisplayName);
            Assert.Throws<ArgumentException>(() => properties.Profile = "2MR");

            var added = presenter.AddPulleyToShaft(shaft, TimingBeltProfiles.Find("GT", "3MR"), 30);
            Assert.AreEqual("GT 3MR", added.BeltProfile.DisplayName);
            var belted = presenter.AddBeltedPulley(added, 36);
            Assert.AreEqual("GT 3MR", belted.BeltProfile.DisplayName);
            Assert.AreEqual(1, presenter.Assembly.Belts.Count);
        }

        [Test]
        public void TestHtdCompatibility_HalfGroovesAreUnchangedAndProfileRemainsAvailable()
        {
            foreach (var profile in HtdProfile.Profiles)
            {
                CollectionAssert.AreEqual(profile.Groove.HalfPoints, HtdPulleyComponent.HalfGroove(profile));
                var pulley = Pulley(profile);
                Assert.IsInstanceOf<HtdPulleyComponent>(pulley);
                Assert.AreSame(profile, pulley.BeltProfile);
            }
        }
    }
}
