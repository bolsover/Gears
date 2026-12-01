using System;
using System.Collections.Generic;

namespace Bolsover.Gears.Calculator
{
    /// <summary>
    /// A point of the tooth sketch on the developed back cone: the distance from the back cone apex (pointC) and the angle
    /// around it, in radians. The valley centre line is at angle 0 and positive angles run in the direction of rotation.
    /// </summary>
    public readonly struct BevelToothPoint
    {
        public BevelToothPoint(double radius, double angle)
        {
            Radius = radius;
            Angle = angle;
        }

        public double Radius { get; }
        public double Angle { get; }

        /// <summary>Position in the plane of the developed back cone (the back cone apex is the origin).</summary>
        public double X => Radius * Math.Cos(Angle);

        public double Y => Radius * Math.Sin(Angle);

        public override string ToString() => $"(r {Radius:0.####}, {Angle * 180.0 / Math.PI:0.####} deg)";
    }
}
