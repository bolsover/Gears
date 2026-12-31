using System.Collections.Generic;
using Bolsover.Gears.Model.Analysis;

namespace Bolsover.Gears.Gui.Views
{
    /// <summary>Optional presentation surface for pair strength screening results.</summary>
    public interface IStrengthGearTrainView
    {
        void ShowStrength(IReadOnlyList<GearPairRating> ratings);
    }
}
