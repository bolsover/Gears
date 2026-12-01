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

    /// <summary>A name/value item that the user added to the property grid.</summary>
    public sealed class PropertyNote
    {
        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
