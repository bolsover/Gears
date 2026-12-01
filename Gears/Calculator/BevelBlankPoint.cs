using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator
{
    /// <summary>A point of the bevel blank sketch: X along the gear axis, Y radial (positive up), both in mm.</summary>
    public readonly struct BevelBlankPoint
    {
        public BevelBlankPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public double X { get; }
        public double Y { get; }

        public static BevelBlankPoint operator +(BevelBlankPoint a, BevelBlankPoint b) => new BevelBlankPoint(a.X + b.X, a.Y + b.Y);
        public static BevelBlankPoint operator -(BevelBlankPoint a, BevelBlankPoint b) => new BevelBlankPoint(a.X - b.X, a.Y - b.Y);
        public static BevelBlankPoint operator *(BevelBlankPoint a, double s) => new BevelBlankPoint(a.X * s, a.Y * s);

        public double Length => Math.Sqrt(X * X + Y * Y);

        public override string ToString() => $"({X:0.####}, {Y:0.####})";
    }
}
