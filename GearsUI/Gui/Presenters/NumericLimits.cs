using System;
using System.ComponentModel;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>The range and precision used by a numeric property editor.</summary>
    public sealed class NumericLimits
    {
        public NumericLimits(decimal minimum, decimal maximum, decimal increment, int decimalPlaces, bool isInteger)
        {
            if (minimum > maximum) throw new ArgumentOutOfRangeException(nameof(minimum));
            if (increment <= 0m) throw new ArgumentOutOfRangeException(nameof(increment));
            if (decimalPlaces < 0 || decimalPlaces > 28) throw new ArgumentOutOfRangeException(nameof(decimalPlaces));

            Minimum = minimum;
            Maximum = maximum;
            Increment = increment;
            DecimalPlaces = decimalPlaces;
            IsInteger = isInteger;
        }

        public decimal Minimum { get; }
        public decimal Maximum { get; }
        public decimal Increment { get; }
        public int DecimalPlaces { get; }
        public bool IsInteger { get; }

        public decimal Clamp(decimal value)
        {
            return Math.Min(Maximum, Math.Max(Minimum, value));
        }
    }
}
