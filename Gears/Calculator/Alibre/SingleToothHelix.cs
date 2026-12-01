using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;

namespace Bolsover.Gears.Calculator.Alibre
{

    /// <summary>
    /// How the tooth of a helical gear is formed: the sketch is swept along a helix about the gear axis (an Alibre helical boss)
    /// instead of being extruded straight. The sketch turns through <see cref="TurnAngle"/> over the face width. Lengths are in
    /// Alibre units (centimetres).
    /// </summary>
    public sealed class SingleToothHelix
    {
        public SingleToothHelix(double angleDeg, bool rightHand, double height, double lead, double pitchRadius)
        {
            AngleDeg = angleDeg;
            RightHand = rightHand;
            Height = height;
            Lead = lead;
            PitchRadius = pitchRadius;
        }

        /// <summary>Helix angle at the pitch circle, in degrees.</summary>
        public double AngleDeg { get; }

        /// <summary>True for a right-hand helix, false for a left-hand helix.</summary>
        public bool RightHand { get; }

        /// <summary>Axial length of the helix: the face width, or half of it for a herringbone gear (see <see cref="SingleToothSketch.IsHerringbone"/>).</summary>
        public double Height { get; }

        /// <summary>Axial advance for one full turn: 2 pi pitch radius / tan(helix angle).</summary>
        public double Lead { get; }

        /// <summary>Pitch radius of the gear (including profile shift).</summary>
        public double PitchRadius { get; }

        /// <summary>Number of turns of the helix over <see cref="Height"/>.</summary>
        public double Revolutions => Height / Lead;

        /// <summary>Angle the tooth section turns through over the face width, in radians.</summary>
        public double TurnAngle => 2.0 * Math.PI * Revolutions;
    }
}
