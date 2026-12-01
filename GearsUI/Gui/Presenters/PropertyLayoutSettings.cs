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

    /// <summary>The property grid layout for every kind of node, plus the sort mode.</summary>
    public sealed class PropertyLayoutSettings
    {
        public PropertySortMode SortMode { get; set; } = PropertySortMode.Category;
        public Dictionary<string, TypePropertyLayout> Types { get; set; } = new Dictionary<string, TypePropertyLayout>();

        /// <summary>The key under which the layout of a node's property object is stored: the name of its type.</summary>
        public static string KeyOf(object properties)
        {
            if (properties == null) throw new ArgumentNullException(nameof(properties));
            return properties.GetType().Name;
        }

        /// <summary>The layout stored for <paramref name="key"/>; null when the user has not changed it.</summary>
        public TypePropertyLayout Find(string key)
        {
            return key != null && Types != null && Types.TryGetValue(key, out var layout) ? layout : null;
        }

        public void Set(string key, TypePropertyLayout layout)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            Types[key] = layout;
        }

        public PropertyLayoutSettings Clone()
        {
            var copy = new PropertyLayoutSettings { SortMode = SortMode };
            foreach (var pair in Types) copy.Types[pair.Key] = pair.Value.Clone();
            return copy;
        }
    }
}
