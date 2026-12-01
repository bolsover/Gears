using System;
using System.ComponentModel;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Editable HTD series selection for an HTD pulley.</summary>
    public sealed class PulleyNodeProperties : PulleyNodePropertiesBase
    {
        private readonly HtdPulleyComponent _htdPulley;

        public PulleyNodeProperties(GearTrainPresenter presenter, HtdPulleyComponent pulley, ShaftMount mount, GearMeshRelation relation)
            : base(presenter, pulley, mount, relation)
        {
            _htdPulley = pulley;
        }

        [Category("Teeth")]
        [DisplayName("HTD series")]
        [Description("The belt profile: Htd3M, Htd5M, Htd8M or Htd14M. The number is the belt pitch in millimetres.")]
        public HtdSeries Series
        {
            get => _htdPulley.Series;
            set => _htdPulley.Series = value;
        }
    }
}
