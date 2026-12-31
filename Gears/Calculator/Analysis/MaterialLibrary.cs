using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Analysis
{
    /// <summary>Built-in, traceable material limit stress numbers and per-assembly custom materials.</summary>
    public static class MaterialLibrary
    {
        public const string ThroughHardenedAlloySteelId = "iso6336-through-hardened-alloy-mq-300hv";
        public const string CaseHardenedSteelId = "iso6336-case-hardened-mq";
        public const string NitridedSteelId = "iso6336-nitrided-mq";
        public const string NodularCastIronId = "iso6336-nodular-cast-iron-mq-250hbw";
        public const string BronzeReferenceId = "bronze-reference-only";

        private static readonly GearMaterial[] Materials =
        {
            new GearMaterial
            {
                Id = ThroughHardenedAlloySteelId,
                Name = "Through-hardened alloy steel (MQ, 300 HV)",
                ContactStressLimitMpa = 766.9,
                BendingStressLimitMpa = 314.5,
                YoungsModulusMpa = 206000.0,
                PoissonsRatio = 0.3,
                StrengthSource = "ISO 6336-5:2016, Table 1, items 25 and 31 (wrought alloy steel, MQ; evaluated at 300 HV). " +
                                 "sigmaHlim = 1.313 x 300 + 373 = 766.9 MPa; sigmaFlim = 0.425 x 300 + 187 = 314.5 MPa.",
                ElasticitySource = "ISO 6336-2:2019 steel-steel elasticity factor; E = 206000 MPa and nu = 0.30 are the equivalent screening inputs."
            },
            new GearMaterial
            {
                Id = CaseHardenedSteelId,
                Name = "Case-hardened wrought steel (MQ)",
                ContactStressLimitMpa = 1500.0,
                BendingStressLimitMpa = 425.0,
                YoungsModulusMpa = 206000.0,
                PoissonsRatio = 0.3,
                StrengthSource = "ISO 6336-5:2016, Table 1, items 42 and 45 (MQ; contact limit for 660-800 HV case hardness; " +
                                 "lower bending value for core hardness of at least 25 HRC).",
                ElasticitySource = "ISO 6336-2:2019 steel-steel elasticity factor; E = 206000 MPa and nu = 0.30 are the equivalent screening inputs."
            },
            new GearMaterial
            {
                Id = NitridedSteelId,
                Name = "Nitriding steel (MQ)",
                ContactStressLimitMpa = 1250.0,
                BendingStressLimitMpa = 420.0,
                YoungsModulusMpa = 206000.0,
                PoissonsRatio = 0.3,
                StrengthSource = "ISO 6336-5:2016, Table 1, items 57 and 63 (nitriding steel, MQ; contact range 650-900 HV).",
                ElasticitySource = "ISO 6336-2:2019 steel-steel elasticity factor; E = 206000 MPa and nu = 0.30 are the equivalent screening inputs."
            },
            new GearMaterial
            {
                Id = NodularCastIronId,
                Name = "Nodular cast iron GGG (MQ, 250 HBW)",
                ContactStressLimitMpa = 569.5,
                BendingStressLimitMpa = 206.5,
                YoungsModulusMpa = 170000.0,
                PoissonsRatio = 0.28,
                StrengthSource = "ISO 6336-5:2016, Table 1, items 11 and 17 (nodular cast iron GGG, MQ; evaluated at 250 HBW). " +
                                 "sigmaHlim = 1.434 x 250 + 211 = 569.5 MPa; sigmaFlim = 0.350 x 250 + 119 = 206.5 MPa.",
                ElasticitySource = "Typical nodular cast-iron elastic properties; E = 170000 MPa and nu = 0.28 are screening assumptions to verify with the supplier."
            },
            new GearMaterial
            {
                Id = BronzeReferenceId,
                Name = "Bronze (reference only)",
                StrengthSource = "No ISO 6336-5:2016 limit stress numbers are supplied for this bronze preset. Manufacturer data is required for a rating.",
                ElasticitySource = "No elastic properties supplied.",
                IsReferenceOnly = true
            }
        };

        /// <summary>Built-in presets; callers receive copies so editing one cannot alter the library defaults.</summary>
        public static IReadOnlyList<GearMaterial> BuiltInMaterials
            => Array.AsReadOnly(Materials.Select(Clone).ToArray());

        /// <summary>Finds a built-in or assembly custom material by ID, or null when it is missing or ambiguous.</summary>
        public static GearMaterial Find(GearAssembly assembly, string materialId)
        {
            if (string.IsNullOrWhiteSpace(materialId)) return null;

            var builtIn = Materials.FirstOrDefault(material => string.Equals(material.Id, materialId, StringComparison.OrdinalIgnoreCase));
            if (builtIn != null) return Clone(builtIn);

            var matches = assembly?.CustomMaterials
                .Where(material => material != null && string.Equals(material.Id, materialId, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            return matches?.Length == 1 ? matches[0] : null;
        }

        /// <summary>True when a material has sourced, positive, finite limits suitable for a rating.</summary>
        public static bool IsRated(GearMaterial material)
        {
            return material != null
                   && !material.IsReferenceOnly
                   && !string.IsNullOrWhiteSpace(material.Name)
                   && !string.IsNullOrWhiteSpace(material.StrengthSource)
                   && IsPositiveFinite(material.ContactStressLimitMpa)
                   && IsPositiveFinite(material.BendingStressLimitMpa);
        }

        /// <summary>Adds a custom material to an assembly, rejecting missing IDs and ID collisions.</summary>
        public static void AddCustomMaterial(GearAssembly assembly, GearMaterial material)
        {
            if (assembly == null) throw new ArgumentNullException(nameof(assembly));
            if (material == null) throw new ArgumentNullException(nameof(material));
            if (string.IsNullOrWhiteSpace(material.Id)) throw new ArgumentException("A custom material requires an identifier.", nameof(material));
            if (Materials.Any(builtIn => string.Equals(builtIn.Id, material.Id, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException($"'{material.Id}' is the identifier of a built-in material.", nameof(material));
            }

            if (assembly.CustomMaterials.Any(existing => existing != null
                                                         && string.Equals(existing.Id, material.Id, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException($"A custom material with identifier '{material.Id}' already exists in the assembly.", nameof(material));
            }

            assembly.CustomMaterials.Add(material);
        }

        private static bool IsPositiveFinite(double? value)
            => value.HasValue && value.Value > 0.0 && !double.IsNaN(value.Value) && !double.IsInfinity(value.Value);

        private static GearMaterial Clone(GearMaterial material)
        {
            return new GearMaterial
            {
                Id = material.Id,
                Name = material.Name,
                ContactStressLimitMpa = material.ContactStressLimitMpa,
                BendingStressLimitMpa = material.BendingStressLimitMpa,
                YoungsModulusMpa = material.YoungsModulusMpa,
                PoissonsRatio = material.PoissonsRatio,
                StrengthSource = material.StrengthSource,
                ElasticitySource = material.ElasticitySource,
                IsReferenceOnly = material.IsReferenceOnly
            };
        }
    }
}