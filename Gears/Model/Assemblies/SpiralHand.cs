using System;
using Bolsover.Gears.Calculator;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>Hand of a spiral tooth trace.</summary>
    public enum SpiralHand
    {
        Left = 0,

        /// <summary>
        /// Looking from the heel towards the apex along the axis, the tooth line advances counter-clockwise from the heel to the toe, like the
        /// thread of a right hand screw. The mate of a right hand gear is a left hand gear.
        /// </summary>
        Right = 1
    }
}
