using System;
using System.Collections.Generic;
using System.Linq;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Assemblies
{

    /// <summary>
    /// Builds the imperial reference tables of gears and meshes: module with its diametral pitch (D.P.) and circular pitch
    /// (C.P.), followed by every calculated length converted to inches.
    /// </summary>
    public static class ImperialReference
    {
        /// <summary>
        /// The pitch conversions of a gear (module, D.P., C.P.; normal and transverse for a helical gear) followed by the
        /// lengths of its parameter table in inches.
        /// </summary>
        public static ImperialTable ForGear(GearComponent gear)
        {
            if (gear == null) return ImperialTable.Empty;

            var rows = new List<ImperialRow>();
            var helix = (gear as InvoluteGearComponent)?.HelixAngleDeg ?? 0.0;
            var helical = helix > 1e-6;

            if (gear.Module > 0)
            {
                if (helical)
                {
                    AddPitchRows(rows, "Normal ", "n", gear.Module);
                    AddPitchRows(rows, "Transverse ", "t", ImperialUnits.TransverseModule(gear.Module, helix));
                }
                else
                {
                    var prefix = gear is WormComponent ? "Axial " : string.Empty;
                    AddPitchRows(rows, prefix, string.Empty, gear.Module);
                }
            }

            var table = GearParameterTables.ForGear(gear);
            AddLengthRows(rows, table.Rows);
            return new ImperialTable(table.Title, rows);
        }

        /// <summary>The lengths of a mesh table (centre distances, diameters, backlash and so on) in inches.</summary>
        public static ImperialTable ForMesh(GearMeshRelation relation)
        {
            var table = GearParameterTables.ForMesh(relation);
            if (table.Rows.Count == 0) return ImperialTable.Empty;

            var rows = new List<ImperialRow>();
            AddLengthRows(rows, table.Rows);
            return new ImperialTable(table.Title, rows);
        }

        private static void AddPitchRows(List<ImperialRow> rows, string prefix, string subscript, double module)
        {
            string Sym(string letter) => subscript.Length == 0 ? letter : letter + "_" + subscript;

            var dp = ImperialUnits.DiametralPitchFromModule(module);
            rows.Add(new ImperialRow(prefix + "Diametral Pitch (D.P.)", Sym("P"), "P = 25.4 / " + Sym("m"),
                module, "mm (module)", dp, "teeth/in"));
            rows.Add(new ImperialRow(prefix + "Circular Pitch (C.P.)", Sym("p"), "p = \u03C0 \u00B7 " + Sym("m") + " = \u03C0 / " + Sym("P"),
                ImperialUnits.CircularPitchMmFromModule(module), "mm",
                ImperialUnits.CircularPitchInchesFromDiametralPitch(dp), "in"));
        }

        private static void AddLengthRows(List<ImperialRow> rows, IEnumerable<GearParameterRow> source)
        {
            foreach (var row in source.Where(r => r.Unit == "mm" && r.ParameterName.IndexOf("Module", StringComparison.OrdinalIgnoreCase) < 0))
            {
                rows.Add(new ImperialRow(row.ParameterName, row.SymbolLatex, "inches = mm / 25.4",
                    row.Value, "mm", ImperialUnits.ToInches(row.Value), "in"));
            }
        }
    }
}
