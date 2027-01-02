using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.DragDrop
{
    /// <summary>The parts that can be chosen from the palette.</summary>
    public static class PartCatalogue
    {
        private static readonly IReadOnlyList<PartSpec> PartsArray = new ReadOnlyCollection<PartSpec>(CreateParts());
        private static readonly Dictionary<string, PartSpec> PartsByKey = PartsArray.ToDictionary(part => part.Key, StringComparer.Ordinal);

        public static IReadOnlyList<PartSpec> All => PartsArray;

        public static PartSpec Get(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A part key is required.", nameof(key));
            if (PartsByKey.TryGetValue(key, out var part)) return part;
            throw new KeyNotFoundException($"No palette part has the key '{key}'.");
        }

        public static bool TryGet(string key, out PartSpec part)
        {
            part = null;
            return !string.IsNullOrWhiteSpace(key) && PartsByKey.TryGetValue(key, out part);
        }

        private static List<PartSpec> CreateParts()
        {
            var parts = new List<PartSpec>
            {
                new PartSpec("shaft", "Shaft", "Shaft", PartKind.Shaft),
                new PartSpec("gear.spur", "Spur and Helical", "Spur gear", PartKind.Spur),
                new PartSpec("gear.helical", "Spur and Helical", "Helical gear", PartKind.Helical),
                new PartSpec("gear.bevel.standard", "Bevel", "Standard", PartKind.Bevel, BevelGearType.Standard),
                new PartSpec("gear.bevel.gleason", "Bevel", "Gleason", PartKind.Bevel, BevelGearType.Gleason),
                new PartSpec("gear.bevel.spiral", "Bevel", "Spiral", PartKind.SpiralBevel),
                new PartSpec("gear.bevel.zerol", "Bevel", "Zerol", PartKind.ZerolBevel),
                new PartSpec("gear.bevel.hypoid-pinion", "Bevel", "Hypoid pinion", PartKind.HypoidPinion),
                new PartSpec("gear.worm", "Worm", "Worm", PartKind.Worm),
                new PartSpec("gear.cycloidal.wheel", "Cycloidal", "Wheel", PartKind.CycloidalWheel,
                    cycloidalRole: CycloidalGearRole.Wheel),
                new PartSpec("gear.cycloidal.pinion", "Cycloidal", "Pinion", PartKind.CycloidalPinion,
                    cycloidalRole: CycloidalGearRole.Pinion),
                new PartSpec("gear.rack", "Mating parts", "Rack", PartKind.Rack),
                new PartSpec("gear.worm-wheel", "Mating parts", "Worm wheel", PartKind.WormWheel)
            };

            foreach (var profile in TimingBeltProfiles.All)
            {
                var profileKey = Slug(profile.Family) + "." + Slug(profile.Name);
                parts.Add(new PartSpec("pulley." + profileKey, "Timing pulley", profile.DisplayName,
                    PartKind.TimingPulley, beltProfile: profile));
            }

            foreach (var profile in ChainProfile.Profiles)
            {
                parts.Add(new PartSpec("sprocket." + Slug(profile.Name), "Sprocket", profile.Name,
                    PartKind.Sprocket, chainSeries: profile.Series));
            }

            return parts;
        }

        private static string Slug(string value)
        {
            return new string(value.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        }
    }
}
