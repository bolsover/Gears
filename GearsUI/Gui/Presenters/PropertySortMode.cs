using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bolsover.Gears.Gui.Views;

namespace Bolsover.Gears.Gui.Presenters
{
    /// <summary>How the property grid orders the properties it shows.</summary>
    public enum PropertySortMode
    {
        /// <summary>Grouped by category, each category sorted alphabetically.</summary>
        Category,

        /// <summary>One flat list sorted alphabetically.</summary>
        Alphabetical,

        /// <summary>Grouped by category, in the order chosen by the user.</summary>
        Custom
    }
}
