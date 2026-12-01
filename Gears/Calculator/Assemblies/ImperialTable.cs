using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>A titled list of <see cref="ImperialRow"/>.</summary>
    public sealed class ImperialTable
    {
        public ImperialTable(string title, IReadOnlyList<ImperialRow> rows)
        {
            Title = title ?? string.Empty;
            Rows = rows ?? new List<ImperialRow>();
        }

        public string Title { get; }

        public IReadOnlyList<ImperialRow> Rows { get; }

        public static ImperialTable Empty { get; } = new ImperialTable(string.Empty, new List<ImperialRow>());
    }
}
