using System;
using System.Collections.Generic;
using Bolsover.Gears.Calculator;
using Bolsover.Gears.Calculator.Assemblies;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>Tooth proportion system of a straight bevel gear.</summary>
    public enum BevelGearType
    {
        /// <summary>Equal addendum m on both gears and a bottom clearance of 0.25 m.</summary>
        Standard = 0,

        /// <summary>
        /// Gleason straight bevel proportions: whole depth 2.188 m + 0.051 mm, clearance 0.188 m + 0.051 mm and unequal
        /// addenda (long pinion addendum, short gear addendum) that depend on the gear ratio.
        /// </summary>
        Gleason = 1
    }
}
