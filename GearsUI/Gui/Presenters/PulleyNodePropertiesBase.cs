using System;
using System.ComponentModel;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Shared editable dimensions for a synchronous timing pulley.</summary>
    public abstract class PulleyNodePropertiesBase
    {
        private readonly ShaftMount _mount;

        protected PulleyNodePropertiesBase(GearTrainPresenter presenter, TimingPulleyComponent pulley, ShaftMount mount, GearMeshRelation relation)
        {
            if (presenter == null) throw new ArgumentNullException(nameof(presenter));
            Pulley = pulley ?? throw new ArgumentNullException(nameof(pulley));
            _mount = mount ?? throw new ArgumentNullException(nameof(mount));
        }

        protected TimingPulleyComponent Pulley { get; }

        [Category("General")]
        [DisplayName("Id")]
        public string Id => Pulley.Id;

        [Category("General")]
        [DisplayName("Type")]
        public string Type => Pulley.TypeName;

        [Category("General")]
        [DisplayName("Name")]
        public string Name
        {
            get => Pulley.Name;
            set
            {
                if (!string.IsNullOrWhiteSpace(value)) Pulley.Name = value;
            }
        }

        [Category("General")]
        [DisplayName("Shaft")]
        public string ShaftId => _mount.Shaft?.Id;

        [Category("Teeth")]
        [DisplayName("Grooves")]
        [Description("Number of grooves (teeth) of the pulley.")]
        public int Teeth
        {
            get => Pulley.Teeth;
            set => Pulley.Teeth = Math.Max(TimingPulleyComponent.AbsoluteMinimumTeeth, value);
        }

        [Category("Teeth")]
        [DisplayName("Below recommended minimum")]
        [Description("True when the pulley has fewer grooves than the belt makers recommend for the profile.")]
        public bool BelowRecommendedMinimum => Pulley.IsBelowRecommendedTeeth;

        [Category("Dimensions")]
        [DisplayName("Width (mm)")]
        [Description("Width of the toothed part, along the axis. A belt of the same width or a little narrower fits.")]
        public double FaceWidth
        {
            get => Pulley.FaceWidth;
            set => Pulley.FaceWidth = value;
        }

        [Category("Dimensions")]
        [DisplayName("Flanges")]
        [Description("Adds a flange disc on each side of the toothed width.")]
        public bool HasFlanges
        {
            get => Pulley.HasFlanges;
            set => Pulley.HasFlanges = value;
        }

        [Category("Dimensions")]
        [DisplayName("Flange height (mm)")]
        [Description("How far a flange reaches beyond the outside diameter.")]
        public double FlangeHeight
        {
            get => Pulley.FlangeHeight;
            set => Pulley.FlangeHeight = value;
        }

        [Category("Dimensions")]
        [DisplayName("Flange thickness (mm)")]
        public double FlangeThickness
        {
            get => Pulley.FlangeThickness;
            set => Pulley.FlangeThickness = value;
        }

        [Category("Dimensions")]
        [DisplayName("Bore diameter (mm)")]
        [Description("Diameter of the bore through the pulley; zero for a solid pulley (the shaft of the editor passes through it).")]
        public double BoreDiameter
        {
            get => Pulley.BoreDiameter;
            set => Pulley.BoreDiameter = Math.Max(0.0, value);
        }

        [Category("Dimensions")]
        [DisplayName("Hub diameter (mm)")]
        [Description("Diameter of the hub on the +Z side of the pulley. The hub shows when it is larger than the bore and its length is positive.")]
        public double HubDiameter
        {
            get => Pulley.HubDiameter;
            set => Pulley.HubDiameter = Math.Max(0.0, value);
        }

        [Category("Dimensions")]
        [DisplayName("Hub length (mm)")]
        [Description("Length of the hub beyond the toothed width (or the flange); zero for no hub.")]
        public double HubLength
        {
            get => Pulley.HubLength;
            set => Pulley.HubLength = Math.Max(0.0, value);
        }

        [Category("Calculated")]
        [DisplayName("Belt pitch (mm)")]
        public double Pitch => Pulley.BeltProfile.Pitch;

        [Category("Calculated")]
        [DisplayName("Pitch diameter (mm)")]
        [Description("Grooves x pitch / pi.")]
        public double PitchDiameter => Pulley.PitchDiameter;

        [Category("Calculated")]
        [DisplayName("Outside diameter (mm)")]
        [Description("Pitch diameter minus twice the pitch line differential.")]
        public double OutsideDiameter => Pulley.OutsideDiameter;

        [Category("Calculated")]
        [DisplayName("Root diameter (mm)")]
        public double RootDiameter => Pulley.RootDiameter;

        [Category("Calculated")]
        [DisplayName("Groove depth (mm)")]
        public double GrooveDepth => Pulley.BeltProfile.ToothHeight;

        [Category("Calculated")]
        [DisplayName("Pitch line differential (mm)")]
        public double PitchLineDifferential => Pulley.BeltProfile.PitchLineDifferential;

        [Category("Position")]
        [DisplayName("Axial offset (mm)")]
        [Description("Position of the pulley's mid-plane along its shaft.")]
        public double AxialOffset
        {
            get => _mount.AxialOffset;
            set => _mount.AxialOffset = value;
        }
    }
}
