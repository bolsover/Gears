using System;
using System.Collections.Generic;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>
    /// Which end of the tolerance band of the ISO 606 tooth form is drawn. The standard gives each of the roller seating radius, the seating
    /// angle, the tooth flank radius and the tip diameter as a minimum and a maximum; the two forms use the values the standard groups
    /// together.
    /// </summary>
    public enum SprocketToothForm
    {
        /// <summary>Maximum seating radius and flank radius, minimum seating angle, maximum tip diameter: the widest gap and the tallest tooth.</summary>
        Maximum,

        /// <summary>Minimum seating radius and flank radius, maximum seating angle, minimum tip diameter: the tightest gap and the shortest tooth.</summary>
        Minimum
    }
}
