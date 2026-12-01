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

    /// <summary>The chosen properties, their order and the added notes for one kind of node (gear, rack, shaft ...).</summary>
    public sealed class TypePropertyLayout
    {
        public List<PropertyLayoutEntry> Entries { get; set; } = new List<PropertyLayoutEntry>();
        public List<PropertyNote> Notes { get; set; } = new List<PropertyNote>();

        public TypePropertyLayout Clone()
        {
            return new TypePropertyLayout
            {
                Entries = Entries.Select(e => new PropertyLayoutEntry { Name = e.Name, Visible = e.Visible }).ToList(),
                Notes = Notes.Select(n => new PropertyNote { Name = n.Name, Value = n.Value }).ToList()
            };
        }
    }
}
