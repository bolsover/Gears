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

    /// <summary>One property of a node in the layout: its name and whether the grid shows it. The position in the list is the custom order.</summary>
    public sealed class PropertyLayoutEntry
    {
        public string Name { get; set; } = string.Empty;
        public bool Visible { get; set; } = true;
    }
}
