using System.Drawing;
using System.Windows.Forms;

namespace Bolsover.Gears.Gui.Views
{
    /// <summary>What to do with several selected parts when they are exported to Alibre.</summary>
    public enum ExportChoice
    {
        Cancel,

        /// <summary>Export each selected part as its own new Alibre part.</summary>
        SeparateParts,

        /// <summary>Export the selected parts as one new Alibre assembly.</summary>
        Assembly
    }
}
