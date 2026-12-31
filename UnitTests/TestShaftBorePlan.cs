using Bolsover.Gears.Calculator.Alibre;
using Bolsover.Gears.Model.Assemblies;
using NUnit.Framework;

namespace UnitTests
{
    /// <summary>The shaft bore cut that is added to exported gears and pulleys.</summary>
    [TestFixture]
    public class TestShaftBorePlan
    {
        private static InvoluteGearComponent MountedGear(double shaftDiameter, int teeth = 30, bool internalGear = false)
        {
            var gear = new InvoluteGearComponent("G1") { Teeth = teeth, Module = 2.0, FaceWidth = 15.0, IsInternal = internalGear };
            var shaft = new Shaft("S1") { Diameter = shaftDiameter };
            shaft.Mount(gear);
            return gear;
        }

        [Test]
        public void TestPlan_GearOnA20MmShaft_HasThatDiameterAndCoversTheFaceWidth()
        {
            var plan = ShaftBorePlan.For(MountedGear(20.0));

            Assert.IsNotNull(plan);
            Assert.AreEqual(20.0, plan.DiameterMm, 1e-9);
            Assert.AreEqual(1.0, plan.Radius, 1e-9, "radius in sketch units (cm)");
            Assert.Greater(plan.Depth, 1.5 * 2.0, "the cut is deeper than the face width (1.5 cm) on both sides of the plane");
        }

        [Test]
        public void TestPlan_GearNotMounted_HasNoBore()
        {
            var gear = new InvoluteGearComponent("G1") { Teeth = 30, Module = 2.0 };
            Assert.IsNull(ShaftBorePlan.For(gear));
        }

        [Test]
        public void TestPlan_ZeroShaftDiameter_HasNoBore()
        {
            Assert.IsNull(ShaftBorePlan.For(MountedGear(0.0)));
        }

        [Test]
        public void TestPlan_ShaftNotSmallerThanTheRoot_HasNoBore()
        {
            // 30 teeth, module 2: pitch diameter 60, root about 55.
            Assert.IsNull(ShaftBorePlan.For(MountedGear(56.0)));
            Assert.IsNotNull(ShaftBorePlan.For(MountedGear(50.0)));
        }

        [Test]
        public void TestPlan_InternalGear_HasNoBore()
        {
            Assert.IsNull(ShaftBorePlan.For(MountedGear(10.0, 60, true)));
        }

        [Test]
        public void TestPlan_FlangedPulleyOnAShaft_CoversTheFlangesAndHub()
        {
            var pulley = new HtdPulleyComponent("P1") { Series = HtdSeries.Htd5M, Teeth = 30, HasFlanges = true, FaceWidth = 15.0 };
            new Shaft("S1") { Diameter = 12.0 }.Mount(pulley);

            var plan = ShaftBorePlan.For(pulley);

            Assert.IsNotNull(plan);
            Assert.AreEqual(12.0, plan.DiameterMm, 1e-9);
            pulley.GetBodyAxialExtent(out var start, out var end);
            Assert.Greater(plan.Depth, (end - start) * 0.1);
        }

        [Test]
        public void TestPlan_PulleyWithExplicitBore_UsesTheBore()
        {
            var pulley = new HtdPulleyComponent("P1") { Series = HtdSeries.Htd5M, Teeth = 30, BoreDiameter = 8.0 };
            var plan = ShaftBorePlan.For(pulley);

            Assert.IsNotNull(plan);
            Assert.AreEqual(8.0, plan.DiameterMm, 1e-9);
        }

        [Test]
        public void TestPlan_PulleyWithoutShaftOrBore_HasNoBore()
        {
            Assert.IsNull(ShaftBorePlan.For(new HtdPulleyComponent("P1") { Series = HtdSeries.Htd5M, Teeth = 30 }));
        }
    }
}
