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

    /// <summary>Reads and writes the default property layout as JSON.</summary>
    public static class PropertyLayoutStore
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>%APPDATA%\Gears\property-layout.json</summary>
        public static string DefaultPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Gears", "property-layout.json");

        /// <summary>Loads the layout; a missing, empty or damaged file gives the built-in layout (everything shown, natural order, no notes).</summary>
        public static PropertyLayoutSettings Load(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    var settings = JsonSerializer.Deserialize<PropertyLayoutSettings>(File.ReadAllText(path), Options);
                    if (settings != null)
                    {
                        if (settings.Types == null) settings.Types = new Dictionary<string, TypePropertyLayout>();
                        foreach (var layout in settings.Types.Values.Where(l => l != null))
                        {
                            if (layout.Entries == null) layout.Entries = new List<PropertyLayoutEntry>();
                            if (layout.Notes == null) layout.Notes = new List<PropertyNote>();
                        }

                        foreach (var key in settings.Types.Where(p => p.Value == null).Select(p => p.Key).ToList()) settings.Types.Remove(key);
                        return settings;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is NotSupportedException)
            {
                // The built-in layout is used.
            }

            return new PropertyLayoutSettings();
        }

        /// <summary>Saves the layout, creating the folder when needed.</summary>
        public static void Save(PropertyLayoutSettings settings, string path)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("A file name is required.", nameof(path));

            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
        }
    }
}
