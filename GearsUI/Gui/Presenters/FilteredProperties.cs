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

    /// <summary>
    /// What the property grid is given instead of a node's property object: only the properties the layout shows, in the layout's order,
    /// followed by the user's notes in the category <see cref="NotesCategory"/>. Reads and writes go to the original object.
    /// </summary>
    public sealed class FilteredProperties : ICustomTypeDescriptor
    {
        public const string NotesCategory = "Notes";

        private readonly object _target;
        private readonly PropertyDescriptorCollection _properties;

        /// <param name="target">The property object whose properties are shown.</param>
        /// <param name="layout">The stored layout for the type of <paramref name="target"/>; null for the natural order.</param>
        /// <param name="sortMode">
        /// With <see cref="PropertySortMode.Custom"/> the categories are given the order in which they appear in the layout; the grid itself
        /// would sort them alphabetically.
        /// </param>
        public FilteredProperties(object target, TypePropertyLayout layout, PropertySortMode sortMode = PropertySortMode.Category)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));

            var byName = TypeDescriptor.GetProperties(target).Cast<PropertyDescriptor>().ToDictionary(p => p.Name);
            var list = new List<PropertyDescriptor>();
            var items = PropertyLayoutResolver.Resolve(target, layout);
            var order = sortMode == PropertySortMode.Custom ? PropertyLayoutResolver.CategoryOrder(items) : null;
            foreach (var item in items)
            {
                if (!item.Visible) continue;
                var descriptor = byName[item.Name];
                if (order != null)
                {
                    // The grid sorts categories by name, so leading tabs (which it does not show) put them in the chosen order.
                    var prefix = new string('\t', order.Count - order.IndexOf(item.Category));
                    descriptor = TypeDescriptor.CreateProperty(target.GetType(), descriptor, new CategoryAttribute(prefix + item.Category));
                }

                if (!descriptor.IsReadOnly && (descriptor.PropertyType == typeof(int) || descriptor.PropertyType == typeof(double)))
                {
                    descriptor = new NumericPropertyDescriptor(descriptor);
                }

                list.Add(descriptor);
            }

            if (layout != null)
            {
                foreach (var note in layout.Notes.Where(n => n != null && !string.IsNullOrWhiteSpace(n.Name))) list.Add(new NoteDescriptor(note));
            }

            _properties = new PropertyDescriptorCollection(list.ToArray(), true);
        }

        /// <summary>The property object behind the filtered view.</summary>
        public object Target => _target;

        public AttributeCollection GetAttributes() => TypeDescriptor.GetAttributes(_target, true);
        public string GetClassName() => TypeDescriptor.GetClassName(_target, true);
        public string GetComponentName() => TypeDescriptor.GetComponentName(_target, true);
        public TypeConverter GetConverter() => TypeDescriptor.GetConverter(_target, true);
        public EventDescriptor GetDefaultEvent() => null;
        public PropertyDescriptor GetDefaultProperty() => null;
        public object GetEditor(Type editorBaseType) => TypeDescriptor.GetEditor(_target, editorBaseType, true);
        public EventDescriptorCollection GetEvents(Attribute[] attributes) => EventDescriptorCollection.Empty;
        public EventDescriptorCollection GetEvents() => EventDescriptorCollection.Empty;
        public PropertyDescriptorCollection GetProperties(Attribute[] attributes) => _properties;
        public PropertyDescriptorCollection GetProperties() => _properties;
        public object GetPropertyOwner(PropertyDescriptor pd) => _target;

        private sealed class NumericPropertyDescriptor : PropertyDescriptor
        {
            private readonly PropertyDescriptor _property;
            private readonly NumericLimits _limits;

            public NumericPropertyDescriptor(PropertyDescriptor property)
                : base(property, new Attribute[] { new EditorAttribute(typeof(NumericUpDownEditor), typeof(UITypeEditor)) })
            {
                _property = property;
                _limits = NumericInputLimits.For(property);
            }

            public override Type ComponentType => _property.ComponentType;
            public override bool IsReadOnly => _property.IsReadOnly;
            public override Type PropertyType => _property.PropertyType;
            public override bool CanResetValue(object component) => _property.CanResetValue(component);
            public override object GetValue(object component) => _property.GetValue(component);
            public override void ResetValue(object component) => _property.ResetValue(component);
            public override bool ShouldSerializeValue(object component) => _property.ShouldSerializeValue(component);

            public override void SetValue(object component, object value)
            {
                var numeric = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                var clamped = _limits.Clamp(numeric);
                object normalized;
                if (PropertyType == typeof(int))
                {
                    normalized = decimal.ToInt32(decimal.Round(clamped, 0, MidpointRounding.AwayFromZero));
                }
                else
                {
                    normalized = decimal.ToDouble(decimal.Round(clamped, 3, MidpointRounding.AwayFromZero));
                }

                _property.SetValue(component, normalized);
                OnValueChanged(component, EventArgs.Empty);
            }
        }

        private sealed class NoteDescriptor : PropertyDescriptor
        {
            private readonly PropertyNote _note;

            public NoteDescriptor(PropertyNote note)
                : base("Note: " + note.Name, new Attribute[]
                {
                    new CategoryAttribute(NotesCategory),
                    new DisplayNameAttribute(note.Name),
                    new DescriptionAttribute("A note added by the user. Notes are kept in the default layout when it is saved.")
                })
            {
                _note = note;
            }

            public override Type ComponentType => typeof(object);
            public override bool IsReadOnly => false;
            public override Type PropertyType => typeof(string);
            public override bool CanResetValue(object component) => false;
            public override object GetValue(object component) => _note.Value;
            public override void ResetValue(object component) { }
            public override bool ShouldSerializeValue(object component) => false;

            public override void SetValue(object component, object value)
            {
                _note.Value = value as string ?? string.Empty;
                OnValueChanged(component, EventArgs.Empty);
            }
        }
    }
}
