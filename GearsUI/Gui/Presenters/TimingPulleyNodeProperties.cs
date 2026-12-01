using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Editable profile selection for a non-HTD timing pulley.</summary>
    public sealed class TimingPulleyNodeProperties : PulleyNodePropertiesBase
    {
        public TimingPulleyNodeProperties(GearTrainPresenter presenter, TimingPulleyComponent pulley, ShaftMount mount, GearMeshRelation relation)
            : base(presenter, pulley, mount, relation)
        {
        }

        [Category("Teeth")]
        [DisplayName("Belt profile")]
        [Description("Choose a profile from this pulley family's catalogue.")]
        [TypeConverter(typeof(TimingBeltProfileNameConverter))]
        public string Profile
        {
            get => Pulley.BeltProfile.Name;
            set
            {
                var profile = TimingBeltProfiles.Find(Pulley.BeltProfile.Family, value);
                if (profile == null) throw new ArgumentException("The profile is not in this timing pulley family.", nameof(value));
                Pulley.BeltProfile = profile;
            }
        }

        internal IReadOnlyList<string> ProfileNames => TimingBeltProfiles.All
            .Where(profile => string.Equals(profile.Family, Pulley.BeltProfile.Family, StringComparison.OrdinalIgnoreCase))
            .Select(profile => profile.Name)
            .ToList();
    }

    internal sealed class TimingBeltProfileNameConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => true;

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) => true;

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            var profileNames = (context?.Instance as TimingPulleyNodeProperties)?.ProfileNames;
            return new StandardValuesCollection(profileNames?.ToArray() ?? Array.Empty<string>());
        }
    }
}
