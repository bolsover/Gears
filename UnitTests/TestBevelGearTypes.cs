using System;
using System.Linq;
using Bolsover.Gears.Calculator.Assemblies;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    /// <summary>Standard and Gleason tooth proportions of straight bevel gears, and how a bevel pair keeps them consistent.</summary>
    [TestFixture]
    public class TestBevelGearTypes
    {
        private const double Tol = 1e-9;

        private static GearAssembly Pair(out BevelGearComponent g1, out BevelGearComponent g2, BevelGearType type, int z1 = 20, int z2 = 40, double shaftAngleDeg = 90.0)
        {
            g1 = new BevelGearComponent("B1") { Teeth = z1, Module = 2.0, PressureAngleDeg = 20.0, FaceWidth = 10.0, ShaftAngleDeg = shaftAngleDeg, BevelType = type };
            g2 = new BevelGearComponent("B2") { Teeth = z2, Module = 2.0, PressureAngleDeg = 20.0, FaceWidth = 10.0 };

            var s1 = new Shaft("S1");
            s1.Mount(g1, 3.0);
            var s2 = new Shaft("S2");
            s2.Mount(g2, -2.0);

            var assembly = new GearAssembly();
            assembly.AddShaft(s1);
            assembly.AddShaft(s2);
            assembly.AddRelation(g1, g2, MeshType.Bevel);
            return assembly;
        }

        [Test]
        public void TestStandard_KeepsEqualAddendaAndTheOriginalClearance()
        {
            Pair(out var g1, out var g2, BevelGearType.Standard).Solve();

            foreach (var gear in new[] { g1, g2 })
            {
                Assert.AreEqual(gear.Module, gear.Addendum, Tol);
                Assert.AreEqual(0.0, gear.ProfileShiftMm, Tol);
                Assert.AreEqual(0.25 * gear.Module, gear.Clearance, Tol);
                Assert.AreEqual(2.25 * gear.Module, gear.WholeDepth, Tol);
                Assert.AreEqual(1.25 * gear.Module, gear.Dedendum, Tol);
            }
        }

        [Test]
        public void TestGleason_ProportionsFollowTheGleasonFormulas()
        {
            Pair(out var pinion, out var gear, BevelGearType.Gleason, 20, 40).Solve();

            var m = 2.0;
            Assert.AreEqual(2.188 * m + 0.051, gear.WholeDepth, Tol);
            Assert.AreEqual(0.188 * m + 0.051, gear.Clearance, Tol);

            var ratio = 2.0;
            var gearAddendum = m * (0.54 + 0.46 / (ratio * ratio));
            Assert.AreEqual(1.31, gearAddendum, 1e-12, "0.54 m + 0.46 m / 4 for m = 2 mm.");
            Assert.AreEqual(gearAddendum, gear.Addendum, 1e-9, "Gear addendum = 0.54 m + 0.46 m / u^2.");
            Assert.AreEqual(2.0 * m - gearAddendum, pinion.Addendum, 1e-9, "The pinion has the rest of the working depth of 2 m.");
            Assert.Greater(pinion.Addendum, gear.Addendum, "The pinion has the long addendum.");
            Assert.AreEqual(pinion.WholeDepth, pinion.Addendum + pinion.Dedendum, Tol);
            Assert.AreEqual(gear.WholeDepth, gear.Addendum + gear.Dedendum, Tol);
            Assert.AreEqual(pinion.Addendum - m, pinion.ProfileShiftMm, Tol);
            Assert.AreEqual(0.0, pinion.ProfileShiftMm + gear.ProfileShiftMm, Tol, "Equal and opposite shifts keep the working depth constant.");
        }

        [Test]
        public void TestGleason_EqualGears_HaveTheStandardAddendum()
        {
            Pair(out var g1, out var g2, BevelGearType.Gleason, 24, 24).Solve();

            Assert.AreEqual(g1.Module, g1.Addendum, 1e-9);
            Assert.AreEqual(g2.Module, g2.Addendum, 1e-9);
        }

        [TestCase(90.0, 20, 36)]
        [TestCase(75.0, 20, 36)]
        [TestCase(110.0, 18, 30)]
        public void TestGleason_AddendaAddUpToTheWorkingDepthForAnyShaftAngle(double shaftAngleDeg, int z1, int z2)
        {
            Pair(out var g1, out var g2, BevelGearType.Gleason, z1, z2, shaftAngleDeg).Solve();

            Assert.AreEqual(2.0 * g1.Module, g1.Addendum + g2.Addendum, 1e-9);
            Assert.AreEqual(g1.VirtualToothRatio, 1.0 / g2.VirtualToothRatio, 1e-9);
        }

        [Test]
        public void TestVirtualToothRatio_For90Degrees_IsTheSquareOfTheToothRatio()
        {
            Pair(out var g1, out var g2, BevelGearType.Gleason, 20, 50).Solve();

            Assert.AreEqual(Math.Pow(20.0 / 50.0, 2.0), g1.VirtualToothRatio, 1e-9);
            Assert.AreEqual(Math.Pow(50.0 / 20.0, 2.0), g2.VirtualToothRatio, 1e-9);
        }

        [Test]
        public void TestSolver_GivesTheDrivenGearTheDriversType()
        {
            var assembly = Pair(out _, out var driven, BevelGearType.Gleason);
            Assert.AreEqual(BevelGearType.Standard, driven.BevelType);

            assembly.Solve();

            Assert.AreEqual(BevelGearType.Gleason, driven.BevelType);
        }

        [Test]
        public void TestGleason_Geometry_UsesTheLongAndShortAddendum()
        {
            Pair(out var pinion, out var gear, BevelGearType.Gleason, 20, 40).Solve();

            foreach (var g in new[] { pinion, gear })
            {
                var profile = g.BuildGeometry().Profile;
                var virtualPitch = g.Module * g.VirtualTeeth / 2.0;
                Assert.AreEqual(g.Addendum, profile.Parameters["addendumRadius"] - virtualPitch, 1e-9, g.Id + " addendum");
                Assert.AreEqual(g.Dedendum, virtualPitch - profile.Parameters["dedendumRadius"], 1e-9, g.Id + " dedendum");
                Assert.AreEqual(g.Clearance, profile.Parameters["clearance"], 1e-9);
            }
        }

        [Test]
        public void TestGleason_Geometry_TipAndRootRadiiAtTheLargeEnd()
        {
            Pair(out var pinion, out _, BevelGearType.Gleason, 20, 40).Solve();

            var mesh = pinion.BuildGeometry().Mesh;
            var radii = LargeEndRadii(pinion, mesh);

            var cosDelta = Math.Cos(pinion.PitchConeAngleRad);
            Assert.AreEqual(pinion.PitchDiameter / 2.0 + pinion.Addendum * cosDelta, radii.Max(), 1e-6, "Tip radius at the large end.");
            Assert.AreEqual(pinion.PitchDiameter / 2.0 - pinion.Dedendum * cosDelta, radii.Min(), 1e-6, "Root radius at the large end.");

            var standard = Pair(out var plain, out _, BevelGearType.Standard, 20, 40);
            standard.Solve();
            var plainTip = LargeEndRadii(plain, plain.BuildGeometry().Mesh).Max();
            Assert.Greater(radii.Max(), plainTip, "The long pinion addendum raises the tip above the standard tip.");
        }

        /// <summary>
        /// Radii of the heel (large end) vertices of the toothed rim: they are at least the cone distance away from the apex, the toe
        /// vertices are closer. The hub and the bore lie inside the root circle and are left out.
        /// </summary>
        private static System.Collections.Generic.List<double> LargeEndRadii(BevelGearComponent gear, Bolsover.Gears.Calculator.GearMesh3DBuilder.Mesh3D mesh)
        {
            var apexZ = gear.ApexAxialPosition;
            var rootRadius = gear.RootDiameter / 2.0;
            return mesh.Vertices
                .Where(v => Math.Sqrt(v.X * v.X + v.Y * v.Y + (v.Z - apexZ) * (v.Z - apexZ)) >= gear.ConeDistance - 1e-9)
                .Select(v => Math.Sqrt(v.X * v.X + v.Y * v.Y))
                .Where(r => r >= rootRadius - 1e-6)
                .ToList();
        }

        [TestCase(BevelGearType.Standard, 20, 40, 90.0)]
        [TestCase(BevelGearType.Standard, 40, 20, 90.0)]
        [TestCase(BevelGearType.Gleason, 20, 36, 75.0)]
        public void TestSolid_ToothEndsAreSquareToThePitchConeAndEdgesRunToTheApex(BevelGearType type, int z1, int z2, double shaftAngleDeg)
        {
            Pair(out var gear, out _, type, z1, z2, shaftAngleDeg).Solve();

            var mesh = gear.BuildGeometry().Mesh;
            var apexZ = gear.ApexAxialPosition;
            var delta = gear.PitchConeAngleRad;
            var re = gear.ConeDistance;
            // The face width runs along the tip cone line (the blank's lineH), so the toe is scaled about the apex by the blank's ratio.
            var scale = gear.CreateBlankProfile().ToeScale;

            var rootRadius = gear.RootDiameter / 2.0;
            var heel = mesh.Vertices.Where(v => Math.Sqrt(v.X * v.X + v.Y * v.Y + (v.Z - apexZ) * (v.Z - apexZ)) >= re - 1e-9
                                                 && Math.Sqrt(v.X * v.X + v.Y * v.Y) >= rootRadius - 1e-6).ToList();
            Assert.IsNotEmpty(heel);
            foreach (var v in heel)
            {
                var radial = Math.Sqrt(v.X * v.X + v.Y * v.Y);
                var along = radial * Math.Sin(delta) + (apexZ - v.Z) * Math.Cos(delta);
                Assert.AreEqual(re, along, 1e-6, "The heel face is perpendicular to the pitch cone line.");
            }

            var tip = heel.OrderByDescending(v => Math.Sqrt(v.X * v.X + v.Y * v.Y)).First();
            Assert.AreEqual(gear.PitchApexToCrown, apexZ - tip.Z, 1e-6, "Pitch apex to crown distance.");

            var toe = mesh.Vertices.Where(v => Math.Sqrt(v.X * v.X + v.Y * v.Y + (v.Z - apexZ) * (v.Z - apexZ)) < re - 1e-9
                                                && Math.Sqrt(v.X * v.X + v.Y * v.Y) > 1e-6).ToList();
            var toeTip = toe.OrderByDescending(v => Math.Sqrt(v.X * v.X + v.Y * v.Y)).First();
            Assert.AreEqual(scale * Math.Sqrt(tip.X * tip.X + tip.Y * tip.Y), Math.Sqrt(toeTip.X * toeTip.X + toeTip.Y * toeTip.Y), 1e-6);
            Assert.AreEqual(scale * (apexZ - tip.Z), apexZ - toeTip.Z, 1e-6, "The tip line runs to the apex.");
        }

        private static double SignedVolume(Bolsover.Gears.Calculator.GearMesh3DBuilder.Mesh3D mesh)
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
        public void TestSolid_FacesPointOutwards()
        {
            Pair(out var gear, out _, BevelGearType.Standard).Solve();

            Assert.Greater(SignedVolume(gear.BuildGeometry().Mesh), 0.0, "Faces must point outwards.");
        }

        [TestCase(BevelGearType.Standard, 20, 40, 90.0)]
        [TestCase(BevelGearType.Standard, 40, 20, 90.0)]
        [TestCase(BevelGearType.Gleason, 20, 36, 75.0)]
        public void TestHubAndBore_DefaultsFollowTheShaftAndFacesPointOutwards(BevelGearType type, int z1, int z2, double shaftAngleDeg)
        {
            Pair(out var gear, out _, type, z1, z2, shaftAngleDeg).Solve();

            Assert.AreEqual(gear.CarrierShaft.Diameter, gear.EffectiveBoreDiameter, Tol, "The automatic bore is the shaft diameter.");
            Assert.AreEqual(1.8 * gear.EffectiveBoreDiameter, gear.EffectiveHubDiameter, Tol, "The automatic hub is 1.8 times the bore.");
            Assert.Greater(gear.EffectiveHubLength, 0.0);
            Assert.Less(gear.EffectiveHubDiameter, gear.RootDiameter);

            var mesh = gear.BuildGeometry().Mesh;
            Assert.Greater(SignedVolume(mesh), 0.0, "Faces must point outwards.");
            AssertMeshIsClosed(mesh);
        }

        /// <summary>Every triangle edge is shared by exactly two triangles (compared by position), so the solid has no holes.</summary>
        private static void AssertMeshIsClosed(Bolsover.Gears.Calculator.GearMesh3DBuilder.Mesh3D mesh)
        {
            string Key(Bolsover.Gears.Model.GearPoint3D v) => Math.Round(v.X, 6) + "|" + Math.Round(v.Y, 6) + "|" + Math.Round(v.Z, 6);
            var edges = new System.Collections.Generic.Dictionary<string, int>();
            for (var i = 0; i + 2 < mesh.TriangleIndices.Count; i += 3)
            {
                var keys = new[]
                {
                    Key(mesh.Vertices[mesh.TriangleIndices[i]]),
                    Key(mesh.Vertices[mesh.TriangleIndices[i + 1]]),
                    Key(mesh.Vertices[mesh.TriangleIndices[i + 2]])
                };
                for (var e = 0; e < 3; e++)
                {
                    var a = keys[e];
                    var b = keys[(e + 1) % 3];
                    if (a == b) continue;
                    var edge = string.CompareOrdinal(a, b) < 0 ? a + ">" + b : b + ">" + a;
                    edges[edge] = edges.TryGetValue(edge, out var count) ? count + 1 : 1;
                }
            }

            Assert.IsEmpty(edges.Where(kv => kv.Value != 2).Take(5).ToList(), "Every edge must be shared by two triangles.");
        }

        [Test]
        public void TestHubAndBore_BoreIsACylinderThroughTheBlankAndTheBackConeCarriesTheHub()
        {
            Pair(out var gear, out _, BevelGearType.Standard, 20, 40).Solve();
            gear.BoreDiameter = 8.0;
            gear.HubDiameter = 16.0;
            gear.HubLength = 6.0;

            var mesh = gear.BuildGeometry().Mesh;
            // var apexZ = gear.ApexAxialPosition;
            // var delta = gear.PitchConeAngleRad;
            double Radial(Bolsover.Gears.Model.GearPoint3D v) => Math.Sqrt(v.X * v.X + v.Y * v.Y);
            // double Along(Bolsover.Gears.Model.GearPoint3D v) => Radial(v) * Math.Sin(delta) + (apexZ - v.Z) * Math.Cos(delta);

            var bore = mesh.Vertices.Where(v => Math.Abs(Radial(v) - 4.0) < 1e-6).ToList();
            Assert.IsNotEmpty(bore, "The bore has a wall of radius 4.");
            Assert.IsEmpty(mesh.Vertices.Where(v => Radial(v) < 4.0 - 1e-6), "Nothing is inside the bore.");

            // The blank has a flat back face (pointF to pointD, square to the axis); the hub stands 6 mm out of it.
            var blank = gear.CreateBlankProfile();
            var backFaceZ = -FaceWidthOffset(gear) - blank.PointF.X;
            var hubRing = mesh.Vertices.Where(v => Math.Abs(Radial(v) - 8.0) < 1e-6).ToList();
            Assert.IsNotEmpty(hubRing);
            var onBackFace = hubRing.Where(v => Math.Abs(v.Z - backFaceZ) < 1e-6).ToList();
            Assert.IsNotEmpty(onBackFace, "The hub meets the flat back face of the blank.");
            var hubEnd = hubRing.Where(v => Math.Abs(v.Z - backFaceZ) > 1e-6).ToList();
            Assert.IsNotEmpty(hubEnd);
            foreach (var v in hubEnd)
            {
                Assert.AreEqual(backFaceZ - 6.0, v.Z, 1e-6, "The hub projects 6 mm behind the back face.");
            }

            gear.GetBodyAxialExtent(out var start, out var end);
            Assert.AreEqual(mesh.Vertices.Min(v => v.Z), start, 1e-6, "The body extent starts at the back of the hub.");
            Assert.AreEqual(mesh.Vertices.Max(v => v.Z), end, 1e-6, "The body extent ends at the front of the teeth.");
            Assert.Greater(SignedVolume(mesh), 0.0);
            AssertMeshIsClosed(mesh);
        }

        [Test]
        public void TestHubAndBore_BackConeAndFrontConeAreParallelAtTheBore()
        {
            Pair(out var gear, out _, BevelGearType.Standard, 40, 20).Solve();

            var mesh = gear.BuildGeometry().Mesh;
            var blank = gear.CreateBlankProfile();
            var boreRadius = gear.EffectiveBoreDiameter / 2.0;
            var wall = mesh.Vertices.Where(v => Math.Abs(Math.Sqrt(v.X * v.X + v.Y * v.Y) - boreRadius) < 1e-6).ToList();

            // The bore runs from the toe face (pointH to the axis) back to the end of the hub behind the flat back face.
            var toeFaceZ = -FaceWidthOffset(gear) - blank.PointH.X;
            var hubEndZ = -FaceWidthOffset(gear) - blank.PointF.X - gear.EffectiveHubLength;
            Assert.That(wall.Max(v => v.Z), Is.EqualTo(toeFaceZ).Within(1e-6), "The bore reaches the toe face.");
            Assert.That(wall.Min(v => v.Z), Is.EqualTo(hubEndZ).Within(1e-6), "The bore reaches back to the end of the hub.");
        }

        /// <summary>Axial shift of the blank frame into the local frame is minus this value: z = -(FaceWidth cos(delta) / 2) - x.</summary>
        private static double FaceWidthOffset(BevelGearComponent gear) => gear.FaceWidth * Math.Cos(gear.PitchConeAngleRad) / 2.0;

        [Test]
        public void TestHubAndBore_NoHubKeepsTheBoreAndTheBackConeRunsStraightToIt()
        {
            Pair(out var gear, out _, BevelGearType.Standard).Solve();
            gear.HasHub = false;

            Assert.AreEqual(0.0, gear.EffectiveHubDiameter, Tol);
            Assert.AreEqual(0.0, gear.EffectiveHubLength, Tol);

            var mesh = gear.BuildGeometry().Mesh;
            var apexZ = gear.ApexAxialPosition;
            var delta = gear.PitchConeAngleRad;
            var boreRadius = gear.EffectiveBoreDiameter / 2.0;
            Assert.IsNotEmpty(mesh.Vertices.Where(v => Math.Abs(Math.Sqrt(v.X * v.X + v.Y * v.Y) - boreRadius) < 1e-6));
            Assert.IsEmpty(mesh.Vertices.Where(v => Math.Sqrt(v.X * v.X + v.Y * v.Y) < boreRadius - 1e-6));
            Assert.IsEmpty(mesh.Vertices.Where(v => Math.Sqrt(v.X * v.X + v.Y * v.Y) * Math.Sin(delta) + (apexZ - v.Z) * Math.Cos(delta) > gear.ConeDistance + 1e-6),
                "Without a hub nothing lies behind the back cone.");
            Assert.Greater(SignedVolume(mesh), 0.0);
            AssertMeshIsClosed(mesh);
        }

        [Test]
        public void TestHubAndBore_UnmountedGearHasHubButNoBore()
        {
            var gear = new BevelGearComponent("U") { Teeth = 20, Module = 2.0, FaceWidth = 10.0 };

            Assert.AreEqual(0.0, gear.EffectiveBoreDiameter, Tol);
            Assert.AreEqual(0.4 * gear.RootDiameter, gear.EffectiveHubDiameter, Tol);

            var mesh = gear.BuildGeometry().Mesh;
            Assert.Greater(SignedVolume(mesh), 0.0);
            AssertMeshIsClosed(mesh);
        }

        [Test]
        public void TestHubAndBore_TheBoreIsLimitedAndBadValuesAreRejected()
        {
            Pair(out var gear, out _, BevelGearType.Standard).Solve();
            gear.CarrierShaft.Diameter = 100.0;
            Assert.AreEqual(gear.MaxBoreDiameter, gear.EffectiveBoreDiameter, Tol, "An oversize shaft limits the automatic bore.");
            Assert.Less(gear.EffectiveBoreDiameter, gear.EffectiveHubDiameter);

            gear.BoreDiameter = gear.MaxBoreDiameter + 1.0;
            Assert.Throws<InvalidOperationException>(() => gear.Validate());

            gear.BoreDiameter = 10.0;
            gear.HubDiameter = 9.0;
            Assert.Throws<InvalidOperationException>(() => gear.Validate(), "The hub must be larger than the bore.");

            gear.HubDiameter = gear.MaxHubDiameter + 1.0;
            Assert.Throws<InvalidOperationException>(() => gear.Validate(), "The hub must stay inside the root circle.");

            gear.HubDiameter = 0.0;
            gear.HubLength = -1.0;
            Assert.Throws<InvalidOperationException>(() => gear.Validate());
        }

        [Test]
        public void TestHubAndBore_BackConeValues()
        {
            KhkPair(BevelGearType.Standard, out var pinion, out var gear).Solve();

            Assert.AreEqual(90.0 - pinion.PitchConeAngleDeg, pinion.BackConeAngleDeg, 1e-9);
            Assert.AreEqual(pinion.PitchDiameter / 2.0 / Math.Cos(pinion.PitchConeAngleRad), pinion.BackConeDistance, 1e-9);
            Assert.AreEqual(pinion.Teeth / Math.Cos(pinion.PitchConeAngleRad), 2.0 * pinion.BackConeDistance / pinion.Module, 1e-9, "The virtual tooth count.");
            Assert.AreEqual(63.43495, pinion.BackConeAngleDeg, 1e-5);
            Assert.AreEqual(26.56505, gear.BackConeAngleDeg, 1e-5);
        }

        [Test]
        public void TestHubAndBore_ShaftCoversTheHub()
        {
            var assembly = Pair(out var gear, out _, BevelGearType.Standard, 40, 20);
            assembly.Solve();

            var shaft = gear.CarrierShaft;
            shaft.GetAxialSpan(out var start, out var end);
            gear.GetBodyAxialExtent(out var bodyStart, out var bodyEnd);
            var offset = shaft.Mounts[0].AxialOffset;

            Assert.AreEqual(offset + bodyStart - shaft.EndMargin, start, 1e-9);
            Assert.AreEqual(offset + bodyEnd + shaft.EndMargin, end, 1e-9);
            Assert.Less(bodyStart, -gear.FaceWidth / 2.0, "The hub reaches behind the face width.");
        }

        [Test]
        public void TestHubAndBore_2DOutlineShowsTheHubAndBoreCircles()
        {
            Pair(out var gear, out _, BevelGearType.Standard).Solve();
            gear.BoreDiameter = 8.0;
            gear.HubDiameter = 14.0;

            var polylines = gear.BuildGeometry().Polylines;
            var rootRadius = gear.RootDiameter / 2.0;
            var radii = polylines.Select(p => p.Select(pt => Math.Sqrt(pt.X * pt.X + pt.Y * pt.Y)).ToList())
                .Where(r => r.Max() - r.Min() < 1e-9 && r[0] < rootRadius - 1e-6).Select(r => r[0]).OrderBy(r => r).ToList();

            CollectionAssert.AreEqual(new[] { 4.0, 7.0 }, radii.Select(r => Math.Round(r, 9)).ToArray());
        }

        [Test]
        public void TestSerializer_RoundTripsTheHubAndBore()
        {
            var assembly = Pair(out var original, out _, BevelGearType.Standard);
            original.BoreDiameter = 8.0;
            original.HasHub = false;
            original.HubDiameter = 15.0;
            original.HubLength = 7.0;
            assembly.Solve();

            var loaded = AssemblySerializer.FromJson(AssemblySerializer.ToJson(assembly));

            var first = (BevelGearComponent)loaded.Shafts[0].Mounts[0].Component;
            Assert.AreEqual(8.0, first.BoreDiameter, Tol);
            Assert.IsFalse(first.HasHub);
            Assert.AreEqual(15.0, first.HubDiameter, Tol);
            Assert.AreEqual(7.0, first.HubLength, Tol);
        }

        [Test]
        public void TestSerializer_FileWithoutAHubLoadsWithTheAutomaticHubAndBore()
        {
            var assembly = Pair(out _, out _, BevelGearType.Standard);
            var json = AssemblySerializer.ToJson(assembly)
                .Replace("\"HasHub\"", "\"IgnoredA\"").Replace("\"BoreDiameter\"", "\"IgnoredB\"")
                .Replace("\"HubDiameter\"", "\"IgnoredC\"").Replace("\"HubLength\"", "\"IgnoredD\"");

            var loaded = AssemblySerializer.FromJson(json);

            var gear = (BevelGearComponent)loaded.Shafts[0].Mounts[0].Component;
            Assert.IsTrue(gear.HasHub);
            Assert.AreEqual(0.0, gear.BoreDiameter, Tol);
            Assert.AreEqual(0.0, gear.HubDiameter, Tol);
            Assert.AreEqual(0.0, gear.HubLength, Tol);
            Assert.AreEqual(gear.CarrierShaft.Diameter, gear.EffectiveBoreDiameter, Tol);
        }

        [Test]
        public void TestGleason_ConeApexesStillCoincide()
        {
            var assembly = Pair(out var g1, out var g2, BevelGearType.Gleason, 20, 36, 75.0);

            assembly.Solve();

            var s1 = assembly.Shafts[0];
            var s2 = assembly.Shafts[1];
            var apex1 = s1.Placement.Origin + s1.Placement.ZAxis * (3.0 + g1.ApexAxialPosition);
            var apex2 = s2.Placement.Origin + s2.Placement.ZAxis * (-2.0 + g2.ApexAxialPosition);
            Assert.AreEqual(0.0, (apex1 - apex2).Length, 1e-5);
        }

        private static GearAssembly KhkPair(BevelGearType type, out BevelGearComponent pinion, out BevelGearComponent gear)
        {
            pinion = new BevelGearComponent("P") { Teeth = 20, Module = 3.0, PressureAngleDeg = 20.0, FaceWidth = 22.0, ShaftAngleDeg = 90.0, BevelType = type };
            gear = new BevelGearComponent("G") { Teeth = 40, Module = 3.0, PressureAngleDeg = 20.0, FaceWidth = 22.0 };
            var s1 = new Shaft("S1");
            s1.Mount(pinion, 0.0);
            var s2 = new Shaft("S2");
            s2.Mount(gear, 0.0);
            var assembly = new GearAssembly();
            assembly.AddShaft(s1);
            assembly.AddShaft(s2);
            assembly.AddRelation(pinion, gear, MeshType.Bevel);
            return assembly;
        }

        [Test]
        public void TestStandard_MatchesPublishedStraightBevelExample()
        {
            // m = 3, 20:40 teeth, 90 degrees, face width 22 (KHK / HZPT Table "Standard straight bevel gears").
            KhkPair(BevelGearType.Standard, out var pinion, out var gear).Solve();

            Assert.AreEqual(26.56505, pinion.PitchConeAngleDeg, 1e-5);
            Assert.AreEqual(63.43495, gear.PitchConeAngleDeg, 1e-5);
            Assert.AreEqual(67.08204, pinion.ConeDistance, 1e-5);
            Assert.AreEqual(3.75, pinion.Dedendum, Tol);
            Assert.AreEqual(3.19960, pinion.DedendumAngleDeg, 1e-5);
            Assert.AreEqual(2.56064, pinion.AddendumAngleDeg, 1e-5);
            Assert.AreEqual(29.12569, pinion.TipConeAngleDeg, 1e-5);
            Assert.AreEqual(23.36545, pinion.RootConeAngleDeg, 1e-5);
            Assert.AreEqual(65.99559, gear.TipConeAngleDeg, 1e-5);
            Assert.AreEqual(60.23535, gear.RootConeAngleDeg, 1e-5);
            Assert.AreEqual(65.3666, pinion.TipDiameter, 1e-4);
            Assert.AreEqual(122.6833, gear.TipDiameter, 1e-4);
            Assert.AreEqual(58.6584, pinion.PitchApexToCrown, 1e-4);
            Assert.AreEqual(27.3167, gear.PitchApexToCrown, 1e-4);
            Assert.AreEqual(22.36068, pinion.RecommendedMaxFaceWidth, 1e-5, "Re / 3 is smaller than 10 m.");
        }

        [Test]
        public void TestGleason_MatchesPublishedExampleApartFromTheDepthConstant()
        {
            // KHK / HZPT Gleason example: ha1 = 4.035, ha2 = 1.965, hf1 = 2.529, hf2 = 4.599 (whole depth 2.188 m); the
            // program adds the 0.051 mm Gleason depth constant, so depths differ by that amount at most.
            KhkPair(BevelGearType.Gleason, out var pinion, out var gear).Solve();

            Assert.AreEqual(4.035, pinion.Addendum, 1e-9);
            Assert.AreEqual(1.965, gear.Addendum, 1e-9);
            Assert.AreEqual(2.529, pinion.Dedendum, GearTolerance);
            Assert.AreEqual(4.599, gear.Dedendum, GearTolerance);
            Assert.AreEqual(2.15903, pinion.DedendumAngleDeg, 0.05);
            Assert.AreEqual(3.92194, gear.DedendumAngleDeg, 0.05);
            Assert.AreEqual(gear.DedendumAngleDeg, pinion.AddendumAngleDeg, 1e-9, "Pinion addendum angle = gear dedendum angle.");
            Assert.AreEqual(pinion.DedendumAngleDeg, gear.AddendumAngleDeg, 1e-9, "Gear addendum angle = pinion dedendum angle.");
            Assert.AreEqual(67.2180, pinion.TipDiameter, 1e-4);
            Assert.AreEqual(121.7575, gear.TipDiameter, 1e-4);
            Assert.AreEqual(58.1955, pinion.PitchApexToCrown, 1e-4);
            Assert.AreEqual(28.2425, gear.PitchApexToCrown, 1e-4);
        }

        private const double GearTolerance = 0.0511;

        [Test]
        public void TestSerializer_RoundTripsTheBevelType()
        {
            var assembly = Pair(out _, out _, BevelGearType.Gleason);
            assembly.Solve();

            var loaded = AssemblySerializer.FromJson(AssemblySerializer.ToJson(assembly));

            var first = (BevelGearComponent)loaded.Shafts[0].Mounts[0].Component;
            Assert.AreEqual(BevelGearType.Gleason, first.BevelType);
            loaded.Solve();
            Assert.AreEqual(BevelGearType.Gleason, ((BevelGearComponent)loaded.Shafts[1].Mounts[0].Component).BevelType);
        }

        [Test]
        public void TestSerializer_FileWithoutATypeLoadsAsStandard()
        {
            var assembly = Pair(out _, out _, BevelGearType.Gleason);
            var json = AssemblySerializer.ToJson(assembly).Replace("\"BevelType\"", "\"Ignored\"");

            var loaded = AssemblySerializer.FromJson(json);

            Assert.AreEqual(BevelGearType.Standard, ((BevelGearComponent)loaded.Shafts[0].Mounts[0].Component).BevelType);
        }

        [Test]
        public void TestRackTip_RoundedTipChangesTheRootFilletAndKeepsASolid()
        {
            Pair(out var sharp, out _, BevelGearType.Standard, 20, 40).Solve();
            var sharpMesh = sharp.BuildGeometry().Mesh;

            Pair(out var rounded, out _, BevelGearType.Standard, 20, 40).Solve();
            rounded.RackTipRadiusFactor = 0.25;
            var roundedMesh = rounded.BuildGeometry().Mesh;

            Assert.Greater(SignedVolume(roundedMesh), 0.0, "Faces must point outwards.");
            AssertMeshIsClosed(roundedMesh);
            Assert.Greater(Math.Abs(SignedVolume(sharpMesh) - SignedVolume(roundedMesh)), 1e-6, "A rounded rack tip gives a different root fillet.");
        }

        [Test]
        public void TestRackTip_FactorOutsideTheRangeIsRejected()
        {
            Pair(out var gear, out _, BevelGearType.Standard).Solve();

            gear.RackTipRadiusFactor = 1.0;
            Assert.Throws<InvalidOperationException>(() => gear.BuildGeometry());
            gear.RackTipRadiusFactor = -0.1;
            Assert.Throws<InvalidOperationException>(() => gear.BuildGeometry());
        }

        [Test]
        public void TestSerializer_RoundTripsTheRackTipRadius()
        {
            var assembly = Pair(out var gear, out _, BevelGearType.Standard);
            gear.RackTipRadiusFactor = 0.3;
            assembly.Solve();

            var loaded = AssemblySerializer.FromJson(AssemblySerializer.ToJson(assembly));

            Assert.AreEqual(0.3, ((BevelGearComponent)loaded.Shafts[0].Mounts[0].Component).RackTipRadiusFactor, Tol);
        }

        [Test]
        public void TestSerializer_FileWithoutARackTipRadiusLoadsAsASharpTip()
        {
            var assembly = Pair(out var gear, out _, BevelGearType.Standard);
            gear.RackTipRadiusFactor = 0.3;
            var json = AssemblySerializer.ToJson(assembly).Replace("\"RackTipRadiusFactor\"", "\"Ignored\"");

            var loaded = AssemblySerializer.FromJson(json);

            Assert.AreEqual(0.0, ((BevelGearComponent)loaded.Shafts[0].Mounts[0].Component).RackTipRadiusFactor, Tol);
        }

        [TestCase(BevelGearType.Standard, 20, 40, 90.0)]
        [TestCase(BevelGearType.Gleason, 20, 36, 75.0)]
        public void TestOutline_ToothIsCentredOnThePositiveXAxis(BevelGearType type, int z1, int z2, double shaftAngleDeg)
        {
            Pair(out var gear, out _, type, z1, z2, shaftAngleDeg).Solve();

            var outline = gear.BuildGeometry().Polylines[0];

            var tipRadius = outline.Max(p => Math.Sqrt(p.X * p.X + p.Y * p.Y));
            var nearAxis = outline.Where(p => p.X > 0.0).OrderBy(p => Math.Abs(p.Y)).First();
            Assert.AreEqual(tipRadius, Math.Sqrt(nearAxis.X * nearAxis.X + nearAxis.Y * nearAxis.Y), 1e-6, "A tooth tip, not a valley, lies on the +X axis.");
        }

        [Test]
        public void TestOutline_ReachesTheToothTipAndRootRadiiOfTheGear()
        {
            Pair(out var gear, out _, BevelGearType.Standard, 20, 40).Solve();

            var radii = gear.BuildGeometry().Polylines[0].Select(p => Math.Sqrt(p.X * p.X + p.Y * p.Y)).ToList();

            Assert.AreEqual(gear.TipDiameter / 2.0, radii.Max(), 1e-6);
            Assert.AreEqual(gear.RootDiameter / 2.0, radii.Min(), 1e-6);
        }
    }
}
