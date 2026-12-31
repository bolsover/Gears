using System;
using System.ComponentModel;
using System.ComponentModel.Design;
using System.Collections.Generic;
using System.Drawing.Design;
using Bolsover.Gears.Model.Analysis;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Editable power-flow inputs shown when the gear-train root node is selected.</summary>
    public sealed class DesignCaseNodeProperties
    {
        private readonly GearTrainPresenter _presenter;

        public DesignCaseNodeProperties(GearTrainPresenter presenter)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        }

        [Category("Design case")]
        [DisplayName("Enabled")]
        [Description("When enabled, power flow and subsequent gear-strength analysis use the inputs below.")]
        public bool Enabled
        {
            get => _presenter.Assembly.DesignCase != null;
            set => _presenter.SetDesignCaseEnabled(value);
        }

        [Category("Design case")]
        [DisplayName("Input power (kW)")]
        public double InputPowerKw
        {
            get => _presenter.Assembly.DesignCase?.InputPowerKw ?? 0.0;
            set => _presenter.EnsureDesignCase().InputPowerKw = value;
        }

        [Category("Design case")]
        [DisplayName("Input speed (rpm)")]
        public double InputSpeedRpm
        {
            get => _presenter.Assembly.DesignCase?.InputSpeedRpm ?? _presenter.InputSpeedRpm;
            set => _presenter.SetDesignCaseInputSpeed(value);
        }

        [Category("Materials")]
        [DisplayName("Custom materials")]
        [Description("Custom materials are saved with this train. Enter both ISO 6336 limit stress numbers in MPa and their source.")]
        [Editor(typeof(CustomMaterialCollectionEditor), typeof(UITypeEditor))]
        public List<GearMaterial> CustomMaterials
        {
            get => _presenter.Assembly.CustomMaterials;
            set
            {
                var existing = _presenter.Assembly.CustomMaterials;
                if (value == null || ReferenceEquals(value, existing)) return;
                existing.Clear();
                existing.AddRange(value);
            }
        }

        [Category("Strength targets")]
        [DisplayName("Application factor")]
        public double ApplicationFactor
        {
            get => _presenter.Assembly.DesignCase?.ApplicationFactor ?? 1.25;
            set => _presenter.EnsureDesignCase().ApplicationFactor = value;
        }

        [Category("Strength targets")]
        [DisplayName("Required life (hours)")]
        public double RequiredLifeHours
        {
            get => _presenter.Assembly.DesignCase?.RequiredLifeHours ?? 20000.0;
            set => _presenter.EnsureDesignCase().RequiredLifeHours = value;
        }

        [Category("Strength targets")]
        [DisplayName("Face load factor")]
        public double FaceLoadFactor
        {
            get => _presenter.Assembly.DesignCase?.FaceLoadFactor ?? 1.3;
            set => _presenter.EnsureDesignCase().FaceLoadFactor = value;
        }

        [Category("Strength factors")]
        [DisplayName("Transverse load factor")]
        [Description("Editable screening input for KH-alpha; use the contact load-sharing factor from the transmission analysis when available.")]
        public double TransverseLoadFactor
        {
            get => _presenter.Assembly.DesignCase?.TransverseLoadFactor ?? 1.25;
            set => _presenter.EnsureDesignCase().TransverseLoadFactor = value;
        }

        [Category("Strength factors")]
        [DisplayName("Bending transverse load factor")]
        [Description("Editable screening input for KF-alpha; use the bending load-sharing factor from the transmission analysis when available.")]
        public double TransverseBendingLoadFactor
        {
            get => _presenter.Assembly.DesignCase?.TransverseBendingLoadFactor ?? 1.35;
            set => _presenter.EnsureDesignCase().TransverseBendingLoadFactor = value;
        }

        [Category("Strength factors")]
        [DisplayName("Contact surface factor")]
        [Description("Composite ZL * Zv * ZR value between 0 and 1; the 0.85 default is an editable screening assumption for lubricant and flank finish.")]
        public double ContactSurfaceFactor
        {
            get => _presenter.Assembly.DesignCase?.ContactSurfaceFactor ?? 0.85;
            set => _presenter.EnsureDesignCase().ContactSurfaceFactor = value;
        }

        [Category("Strength factors")]
        [DisplayName("Dynamic factor override")]
        [Description("Optional user-supplied Kv. Leave empty to use the grade/velocity screening estimate; a full ISO dynamic method needs additional data.")]
        public double? DynamicFactorOverride
        {
            get => _presenter.Assembly.DesignCase?.DynamicFactorOverride;
            set => _presenter.EnsureDesignCase().DynamicFactorOverride = value;
        }

        [Category("Strength targets")]
        [DisplayName("Minimum pitting safety")]
        public double MinPittingSafety
        {
            get => _presenter.Assembly.DesignCase?.MinPittingSafety ?? 1.0;
            set => _presenter.EnsureDesignCase().MinPittingSafety = value;
        }

        [Category("Strength targets")]
        [DisplayName("Minimum bending safety")]
        public double MinBendingSafety
        {
            get => _presenter.Assembly.DesignCase?.MinBendingSafety ?? 1.4;
            set => _presenter.EnsureDesignCase().MinBendingSafety = value;
        }
    }
}