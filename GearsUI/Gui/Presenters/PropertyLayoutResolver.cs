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

    /// <summary>Combines the properties that a node object really has with a stored layout.</summary>
    public static class PropertyLayoutResolver
    {
        /// <summary>
        /// Lists every browsable property of <paramref name="properties"/>: first those named in <paramref name="layout"/>, in the stored order
        /// and with the stored visibility, then the remaining ones (for example properties added later) in their natural order and visible.
        /// Stored names that no longer exist are dropped.
        /// </summary>
        public static List<PropertyListItem> Resolve(object properties, TypePropertyLayout layout)
        {
            if (properties == null) throw new ArgumentNullException(nameof(properties));

            var actual = TypeDescriptor.GetProperties(properties)
                .Cast<PropertyDescriptor>()
                .Where(p => p.IsBrowsable)
                .ToList();
            var byName = actual.ToDictionary(p => p.Name);

            var result = new List<PropertyListItem>();
            var used = new HashSet<string>();
            if (layout != null)
            {
                foreach (var entry in layout.Entries)
                {
                    if (entry == null || !byName.TryGetValue(entry.Name ?? string.Empty, out var descriptor) || !used.Add(entry.Name)) continue;
                    result.Add(CreateItem(descriptor, entry.Visible));
                }
            }

            foreach (var descriptor in actual)
            {
                if (used.Add(descriptor.Name)) result.Add(CreateItem(descriptor, true));
            }

            return result;
        }

        /// <summary>
        /// The categories of <paramref name="items"/> in the order in which they first appear in the list. This is the order in which the grid
        /// shows the categories when the sort mode is <see cref="PropertySortMode.Custom"/>.
        /// </summary>
        public static List<string> CategoryOrder(IEnumerable<PropertyListItem> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            var order = new List<string>();
            foreach (var item in items)
            {
                if (!order.Contains(item.Category)) order.Add(item.Category);
            }

            return order;
        }

        /// <summary>
        /// Arranges <paramref name="items"/> so that the properties of a category are next to each other, keeping the order of the categories
        /// and the order of the properties inside each category.
        /// </summary>
        public static List<PropertyListItem> GroupByCategory(IEnumerable<PropertyListItem> items)
        {
            var list = items.ToList();
            return CategoryOrder(list).SelectMany(category => list.Where(i => i.Category == category)).ToList();
        }

        /// <summary>
        /// Moves the whole category <paramref name="category"/> of <paramref name="items"/> one place up (<paramref name="delta"/> = -1) or down (1)
        /// among the categories. Returns the new list, or null when the category cannot move that way.
        /// </summary>
        public static List<PropertyListItem> MoveCategory(IEnumerable<PropertyListItem> items, string category, int delta)
        {
            var grouped = GroupByCategory(items);
            var order = CategoryOrder(grouped);
            var index = order.IndexOf(category);
            var target = index + delta;
            if (index < 0 || target < 0 || target >= order.Count) return null;

            order.RemoveAt(index);
            order.Insert(target, category);
            return order.SelectMany(c => grouped.Where(i => i.Category == c)).ToList();
        }

        /// <summary>Stores the order and visibility of <paramref name="items"/> as the layout, keeping the notes of <paramref name="notes"/>.</summary>
        public static TypePropertyLayout ToLayout(IEnumerable<PropertyListItem> items, IEnumerable<PropertyNote> notes)
        {
            var layout = new TypePropertyLayout();
            foreach (var item in items) layout.Entries.Add(new PropertyLayoutEntry { Name = item.Name, Visible = item.Visible });
            foreach (var note in notes) layout.Notes.Add(new PropertyNote { Name = note.Name, Value = note.Value });
            return layout;
        }

        private static PropertyListItem CreateItem(PropertyDescriptor descriptor, bool visible)
        {
            return new PropertyListItem
            {
                Name = descriptor.Name,
                DisplayName = descriptor.DisplayName,
                Category = descriptor.Category,
                Visible = visible
            };
        }
    }
}
