using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Views
{
    internal static class TimingBeltDataSheet
    {
        internal static string Create(string family)
        {
            var profiles = TimingBeltProfiles.All
                .Where(profile => string.Equals(profile.Family, family, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (profiles.Count == 0) throw new ArgumentException("The timing belt family is not in the catalogue.", nameof(family));

            var text = new StringBuilder();
            text.AppendLine(family + " synchronous belts and pulleys, dimensions in mm");
            text.AppendLine();
            text.AppendLine("Profile  Pitch   PLD      Groove depth   Belt tooth   Belt thick.   Min. teeth   Std. width");
            foreach (var profile in profiles)
            {
                text.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0,-8} {1,-7:0.###} {2,-8:0.####} {3,-14:0.##} {4,-12:0.##} {5,-13:0.##} {6,-12} {7:0.##}",
                    profile.Name, profile.Pitch, profile.PitchLineDifferential, profile.ToothHeight, profile.BeltToothHeight,
                    profile.BeltThickness, profile.MinimumTeeth, profile.StandardBeltWidth));
            }

            text.AppendLine();
            text.AppendLine("Pitch diameter     d = z p / pi");
            text.AppendLine("Outside diameter   d_o = d - 2 PLD   (PLD = pitch line differential)");
            text.AppendLine("Root diameter      d_r = d_o - 2 x pulley groove depth");
            text.AppendLine();
            if (family.Equals("HTD", StringComparison.OrdinalIgnoreCase))
            {
                text.AppendLine("The groove is the negative of the belt tooth: a bottom arc, flanks and a rounded edge.");
                text.AppendLine("The 3M head radius, foot radius and width are approximate.");
            }
            else if (family.Equals("Classical", StringComparison.OrdinalIgnoreCase))
            {
                text.AppendLine("ISO 5294:1989 pulley pitches and groove form; ISO 5296-1:1989 belt pitch codes.");
                text.AppendLine("Classical grooves use a flat bottom, bottom fillets, straight flanks and a rounded tip edge.");
            }
            else
            {
                text.AppendLine("Gates PowerGrip GT curvilinear tooth forms: 2MR, 3MR and 5MR.");
                text.AppendLine("GT grooves use a curved bottom, tangent flanks and a rounded edge.");
            }

            text.AppendLine("Dimensions are for the modeled profile and reference only; confirm manufacturing dimensions against the applicable standard or manufacturer data.");
            return text.ToString();
        }
    }
}
