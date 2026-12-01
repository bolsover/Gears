using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{
    /// <summary>
    /// A titled table of calculated parameters: name, symbol, formula, value and unit, as shown by the single gear editor.
    /// </summary>
    public sealed class GearParameterTable
    {
        public GearParameterTable(string title, IReadOnlyList<GearParameterRow> rows)
        {
            Title = title ?? string.Empty;
            Rows = rows ?? new List<GearParameterRow>();
        }

        public string Title { get; }

        public IReadOnlyList<GearParameterRow> Rows { get; }

        public static GearParameterTable Empty { get; } = new GearParameterTable(string.Empty, new List<GearParameterRow>());
    }
}
