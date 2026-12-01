using System;
using System.Collections.Generic;
using Bolsover.Gears.Calculator.Assemblies;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>The two kinds of gear of a cycloidal pair: cycloidal gears are always designed as a wheel and a pinion.</summary>
    public enum CycloidalGearRole
    {
        /// <summary>The larger gear: teeth with a rounded tip and radial flanks, as half a tooth pitch wide at the pitch circle.</summary>
        Wheel,

        /// <summary>The smaller gear (a leaved pinion): narrower teeth, with a profile that depends on the number of leaves.</summary>
        Pinion
    }
}
