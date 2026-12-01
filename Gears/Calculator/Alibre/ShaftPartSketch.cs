using System;
using System.Linq;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// What an Alibre part for a shaft or a planetary carrier is made of: a circle of the shaft radius on the XY plane, extruded along Z
    /// to the length of the shaft. Needs no Alibre. Lengths are in centimetres, the unit of Alibre part sketches and features.
    /// </summary>
    public sealed class ShaftPartSketch
    {
        public ShaftPartSketch(string partName, double radius, double length, bool isCarrier)
        {
            PartName = partName;
            Radius = radius;
            Length = length;
            IsCarrier = isCarrier;
        }

        public string PartName { get; }

        /// <summary>Radius of the shaft or carrier plate in centimetres.</summary>
        public double Radius { get; }

        /// <summary>Length of the shaft, or thickness of the carrier plate, in centimetres.</summary>
        public double Length { get; }

        /// <summary>True for the plate of a planetary carrier, false for an ordinary shaft.</summary>
        public bool IsCarrier { get; }
    }
}
