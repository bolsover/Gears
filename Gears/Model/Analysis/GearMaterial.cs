namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Material strength limits and their traceable source, stored with a gear assembly when user-defined.</summary>
    public sealed class GearMaterial
    {
        /// <summary>Stable identifier used by <see cref="Assemblies.GearComponent.MaterialId"/>.</summary>
        public string Id { get; set; }

        /// <summary>Display name of the material and heat treatment.</summary>
        public string Name { get; set; }

        /// <summary>ISO 6336 contact limit stress number in MPa; null when no value is supplied.</summary>
        public double? ContactStressLimitMpa { get; set; }

        /// <summary>ISO 6336 tooth-root bending limit stress number in MPa; null when no value is supplied.</summary>
        public double? BendingStressLimitMpa { get; set; }

        /// <summary>Young's modulus in MPa, required for the Hertz elasticity factor.</summary>
        public double? YoungsModulusMpa { get; set; }

        /// <summary>Poisson ratio, required for the Hertz elasticity factor.</summary>
        public double? PoissonsRatio { get; set; }

        /// <summary>Published source or test report from which the strength limits were taken.</summary>
        public string StrengthSource { get; set; }

        /// <summary>Source or assumption for the elastic properties.</summary>
        public string ElasticitySource { get; set; }

        /// <summary>True when the entry is descriptive only and does not provide strength limits for rating.</summary>
        public bool IsReferenceOnly { get; set; }
    }
}