using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>A reference circle drawn in the sketch to document a diameter; it is not part of the profile.</summary>
    public sealed class ToothSketchReferenceCircle
    {
        public ToothSketchReferenceCircle(string name, double radius)
        {
            Name = name;
            Radius = radius;
        }

        public string Name { get; }

        /// <summary>Radius in Alibre sketch units (centimetres).</summary>
        public double Radius { get; }
    }
}
