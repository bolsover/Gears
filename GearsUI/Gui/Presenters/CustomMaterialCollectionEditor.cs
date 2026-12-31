using System.Collections.Generic;
using System.ComponentModel.Design;
using Bolsover.Gears.Model.Analysis;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>Collection editor used to define custom materials in the train-root property grid.</summary>
    public sealed class CustomMaterialCollectionEditor : CollectionEditor
    {
        public CustomMaterialCollectionEditor() : base(typeof(List<GearMaterial>))
        {
        }
    }
}