using System;
using System.ComponentModel;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Editable view of a shaft in the property grid.</summary>
    public sealed class ShaftNodeProperties
    {
        private readonly GearTrainPresenter _presenter;
        private readonly Shaft _shaft;

        public ShaftNodeProperties(GearTrainPresenter presenter, Shaft shaft)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            _shaft = shaft ?? throw new ArgumentNullException(nameof(shaft));
        }

        [Category("General")]
        [DisplayName("Id")]
        public string Id => _shaft.Id;

        [Category("General")]
        [DisplayName("Input shaft")]
        public bool IsInput => _presenter.IsInputShaft(_shaft);

        [Category("Dimensions")]
        [DisplayName("Diameter (mm)")]
        public double Diameter
        {
            get => _shaft.Diameter;
            set => _shaft.Diameter = value;
        }

        [Category("Dimensions")]
        [DisplayName("Length (mm, 0 = automatic)")]
        public double Length
        {
            get => _shaft.Length;
            set => _shaft.Length = Math.Max(0.0, value);
        }

        [Category("Dimensions")]
        [DisplayName("End margin (mm)")]
        public double EndMargin
        {
            get => _shaft.EndMargin;
            set => _shaft.EndMargin = Math.Max(0.0, value);
        }

        [Category("Power flow")]
        [DisplayName("Relative output share")]
        [Description("Relative share of the total output power assigned to this shaft; shares are normalized across the output shafts.")]
        public double OutputShare
        {
            get => _shaft.OutputShare;
            set => _shaft.OutputShare = value;
        }

        [Category("Position")]
        [DisplayName("Rotation (deg)")]
        [Description("Input angle of the input shaft. For other shafts this is solved from the meshing and cannot be edited.")]
        public double RotationDeg
        {
            get => _shaft.RotationRad * 180.0 / Math.PI;
            set
            {
                if (_presenter.IsInputShaft(_shaft)) _shaft.RotationRad = value * Math.PI / 180.0;
            }
        }

        [Category("Position")]
        [DisplayName("Floating position editable")]
        [ReadOnly(true)]
        [Description("Only the first shaft of a floating group can move the group; connected shafts are solved from their relations.")]
        public bool FloatingPositionEditable => _presenter.IsFloatingGroupRoot(_shaft);

        [Category("Position")]
        [DisplayName("Origin X (mm)")]
        [Description("Edit the world X coordinate of the first shaft in a floating group.")]
        public double OriginX
        {
            get => _shaft.Placement.Origin.X;
            set => SetFloatingOrigin(new Vector3D(value, _shaft.Placement.Origin.Y, _shaft.Placement.Origin.Z));
        }

        [Category("Position")]
        [DisplayName("Origin Y (mm)")]
        [Description("Edit the world Y coordinate of the first shaft in a floating group.")]
        public double OriginY
        {
            get => _shaft.Placement.Origin.Y;
            set => SetFloatingOrigin(new Vector3D(_shaft.Placement.Origin.X, value, _shaft.Placement.Origin.Z));
        }

        [Category("Position")]
        [DisplayName("Origin Z (mm)")]
        [Description("Edit the world Z coordinate of the first shaft in a floating group.")]
        public double OriginZ
        {
            get => _shaft.Placement.Origin.Z;
            set => SetFloatingOrigin(new Vector3D(_shaft.Placement.Origin.X, _shaft.Placement.Origin.Y, value));
        }

        [Category("Position")]
        [DisplayName("Origin (mm)")]
        public string Origin => _shaft.Placement.Origin.ToString();

        private void SetFloatingOrigin(Vector3D origin)
        {
            if (!_presenter.IsFloatingGroupRoot(_shaft))
            {
                throw new InvalidOperationException("Only the first shaft of a floating group can be repositioned.");
            }

            var placement = _shaft.Placement;
            _shaft.Placement = new Placement3D(origin, placement.ZAxis, placement.XAxis);
        }
    }
}
