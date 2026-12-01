using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{
    /// <summary>
    /// Conversions between metric gear data (module, millimetres) and the imperial equivalents (diametral pitch, circular pitch
    /// in inches). All gear design and calculation stays metric; these conversions are a reference for the user only.
    /// <para>
    /// Relationships (Elements of Metric Gear Technology): diametral pitch <c>P = 25.4 / m</c> (teeth per inch),
    /// module <c>m = 25.4 / P</c>, circular pitch <c>p = pi * m</c> millimetres, or <c>pi / P</c> inches.
    /// </para>
    /// </summary>
    public static class ImperialUnits
    {
        /// <summary>Millimetres in one inch (exact).</summary>
        public const double MillimetresPerInch = 25.4;

        public static double ToInches(double millimetres) => millimetres / MillimetresPerInch;

        public static double ToMillimetres(double inches) => inches * MillimetresPerInch;

        /// <summary>Diametral pitch (teeth per inch of pitch diameter) from the module (mm): <c>P = 25.4 / m</c>.</summary>
        public static double DiametralPitchFromModule(double module)
        {
            if (module <= 0) throw new ArgumentOutOfRangeException(nameof(module), "The module must be positive.");
            return MillimetresPerInch / module;
        }

        /// <summary>Module (mm) from the diametral pitch: <c>m = 25.4 / P</c>.</summary>
        public static double ModuleFromDiametralPitch(double diametralPitch)
        {
            if (diametralPitch <= 0) throw new ArgumentOutOfRangeException(nameof(diametralPitch), "The diametral pitch must be positive.");
            return MillimetresPerInch / diametralPitch;
        }

        /// <summary>Circular pitch in millimetres from the module: <c>p = pi * m</c>.</summary>
        public static double CircularPitchMmFromModule(double module)
        {
            if (module <= 0) throw new ArgumentOutOfRangeException(nameof(module), "The module must be positive.");
            return Math.PI * module;
        }

        /// <summary>Circular pitch in inches from the module: <c>p = pi * m / 25.4</c>, which equals <c>pi / P</c>.</summary>
        public static double CircularPitchInchesFromModule(double module) => ToInches(CircularPitchMmFromModule(module));

        /// <summary>Circular pitch in inches from the diametral pitch: <c>p = pi / P</c>.</summary>
        public static double CircularPitchInchesFromDiametralPitch(double diametralPitch)
        {
            if (diametralPitch <= 0) throw new ArgumentOutOfRangeException(nameof(diametralPitch), "The diametral pitch must be positive.");
            return Math.PI / diametralPitch;
        }

        /// <summary>Diametral pitch from a circular pitch in inches: <c>P = pi / p</c>.</summary>
        public static double DiametralPitchFromCircularPitchInches(double circularPitchInches)
        {
            if (circularPitchInches <= 0) throw new ArgumentOutOfRangeException(nameof(circularPitchInches), "The circular pitch must be positive.");
            return Math.PI / circularPitchInches;
        }

        /// <summary>Transverse module of a helical gear: <c>m_t = m_n / cos(beta)</c>.</summary>
        public static double TransverseModule(double normalModule, double helixAngleDeg)
        {
            return normalModule / Math.Cos(helixAngleDeg * Math.PI / 180.0);
        }
    }
}
