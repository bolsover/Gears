using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>
    /// Where the rollers of a <see cref="RollerChain"/> are, in the frame of the driver sprocket's shaft (the driver on the axis, the driven
    /// sprocket at the centre distance along the line of centres at the angle of the chain). The rollers are equally spaced along the path
    /// round the two pitch circles and registered on the tooth gaps by <see cref="ChainRegistration"/>.
    /// </summary>
    public sealed class RollerChainLayout
    {
        private RollerChainLayout(IReadOnlyList<GearPoint> rollers, ChainRegistration registration)
        {
            Rollers = rollers;
            Registration = registration;
        }

        /// <summary>The centres of the rollers, roller 0 first; link k joins roller k and roller k + 1 (the last joins roller n - 1 and roller 0).</summary>
        public IReadOnlyList<GearPoint> Rollers { get; }

        /// <summary>Distance between rollers along the path, in chain pitches (close to one).</summary>
        public double Spacing => Registration.Spacing;

        /// <summary>The registration of the chain on the sprockets for the driver phase of the layout.</summary>
        public ChainRegistration Registration { get; }

        /// <summary>Registers the chain for the given total rotation of the driver sprocket (shaft rotation plus mount phase offset).</summary>
        public static ChainRegistration Register(RollerChain chain, double driverPhaseRad) => ChainRegistration.Compute(chain, driverPhaseRad);

        public static RollerChainLayout Build(RollerChain chain, double driverPhaseRad = 0.0)
        {
            if (chain == null) throw new ArgumentNullException(nameof(chain));
            chain.Validate();

            var radiusA = chain.Driver.PitchDiameter / 2.0;
            var radiusB = chain.Driven.PitchDiameter / 2.0;
            var distance = chain.CentreDistance;
            var theta = chain.CentreLineAngleDeg * Math.PI / 180.0;
            var cosTheta = Math.Cos(theta);
            var sinTheta = Math.Sin(theta);
            var stepA = 2.0 * Math.PI / chain.Driver.Teeth;
            var stepB = 2.0 * Math.PI / chain.Driven.Teeth;

            var nx = (radiusA - radiusB) / distance;
            var ny = Math.Sqrt(Math.Max(0.0, 1.0 - nx * nx));
            var upper = Math.Atan2(ny, nx);
            var lower = Math.Atan2(-ny, nx);

            var registration = ChainRegistration.Compute(chain, driverPhaseRad);
            var drivenArc = registration.DrivenArcPitches;
            var run = registration.RunPitches;
            var driverArc = registration.DriverArcPitches;
            var count = chain.LinkCount;

            GearPoint Rotate(double x, double y) => new GearPoint(x * cosTheta - y * sinTheta, x * sinTheta + y * cosTheta);

            var drivenUpper = new[] { distance + radiusB * Math.Cos(upper), radiusB * Math.Sin(upper) };
            var driverUpper = new[] { radiusA * Math.Cos(upper), radiusA * Math.Sin(upper) };
            var driverLower = new[] { radiusA * Math.Cos(lower), radiusA * Math.Sin(lower) };
            var drivenLower = new[] { distance + radiusB * Math.Cos(lower), radiusB * Math.Sin(lower) };

            // The point at a position along the path, in pitches.
            GearPoint PointAt(double u)
            {
                if (u <= drivenArc)
                {
                    var angle = lower + u * stepB;
                    return Rotate(distance + radiusB * Math.Cos(angle), radiusB * Math.Sin(angle));
                }

                u -= drivenArc;
                if (u <= run)
                {
                    var t = run > 1e-12 ? u / run : 0.0;
                    return Rotate(drivenUpper[0] + (driverUpper[0] - drivenUpper[0]) * t, drivenUpper[1] + (driverUpper[1] - drivenUpper[1]) * t);
                }

                u -= run;
                if (u <= driverArc)
                {
                    var angle = upper + u * stepA;
                    return Rotate(radiusA * Math.Cos(angle), radiusA * Math.Sin(angle));
                }

                u -= driverArc;
                var v = run > 1e-12 ? Math.Min(1.0, u / run) : 0.0;
                return Rotate(driverLower[0] + (drivenLower[0] - driverLower[0]) * v, driverLower[1] + (drivenLower[1] - driverLower[1]) * v);
            }

            var rollers = new List<GearPoint>(count);
            for (var k = 0; k < count; k++) rollers.Add(PointAt(registration.FirstRollerPosition + k * registration.Spacing));

            return new RollerChainLayout(rollers, registration);
        }
    }
}
