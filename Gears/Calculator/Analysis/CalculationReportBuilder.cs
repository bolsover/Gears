using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Analysis
{
    /// <summary>Builds a self-contained HTML record from the saved inputs and calculated results.</summary>
    public static class CalculationReportBuilder
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string BuildHtml(CalculationReportData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            var html = new StringBuilder();
            html.AppendLine("<!doctype html>");
            html.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Gear calculation report</title>");
            html.AppendLine(
                "<style>body{font:14px Segoe UI,Arial,sans-serif;color:#202124;margin:28px}h1,h2{color:#174a70}h2{border-bottom:1px solid #9aa8b2;padding-bottom:4px;margin-top:28px}table{border-collapse:collapse;width:100%;margin:8px 0 18px;page-break-inside:auto}th,td{border:1px solid #aeb8bf;padding:5px 7px;text-align:left;vertical-align:top}th{background:#e8eef2}tr{page-break-inside:avoid}.notice{border:1px solid #c78622;background:#fff8e6;padding:10px}.muted{color:#555}</style></head><body>");
            html.AppendLine("<h1>Gear calculation report</h1>");
            html.AppendLine(
                "<p class=\"notice\"><strong>Screening only:</strong> strength results are estimates based on ISO 6336, not a complete standards calculation, certification, or approval for manufacture. An engineer must verify the assumptions and final design.</p>");

            AppendProjectDetails(html, data);
            AppendDesignCase(html, data.Assembly.DesignCase);
            AppendGeometry(html, data.Assembly);
            AppendGearTrain(html, data.GearTrainReport);
            AppendPowerFlow(html, data.PowerFlowReport);
            AppendStrength(html, data.StrengthRatings);
            AppendWarnings(html, data);
            AppendAssumptions(html);
            html.AppendLine("<h2>Program</h2>");
            AppendTableStart(html, "Version");
            AppendRow(html, data.ProgramVersion ?? "Not available");
            html.AppendLine("</tbody></table>");
            html.AppendLine("</body></html>");
            return html.ToString();
        }

        private static void AppendProjectDetails(StringBuilder html, CalculationReportData data)
        {
            html.AppendLine("<h2>Project details</h2>");
            AppendTableStart(html, "Project", "Author", "Revision");
            AppendRow(html, Optional(data.Project), Optional(data.Author), Optional(data.Revision));
            html.AppendLine("</tbody></table>");
        }

        private static void AppendDesignCase(StringBuilder html, DesignCase designCase)
        {
            html.AppendLine("<h2>Design case inputs</h2>");
            if (designCase == null)
            {
                html.AppendLine("<p>No load design case is saved. Power flow and strength ratings are not available.</p>");
                return;
            }

            AppendTableStart(html, "Input", "Value", "Units", "Origin");
            AppendRow(html, "Input power", Format(designCase.InputPowerKw), "kW", "User input");
            AppendRow(html, "Input speed", Format(designCase.InputSpeedRpm), "rpm", "User input");
            AppendRow(html, "Application factor (KA)", Format(designCase.ApplicationFactor), "-", "User input / assumption");
            AppendRow(html, "Required life", Format(designCase.RequiredLifeHours), "h", "User input");
            AppendRow(html, "Face load factor (KH-beta)", Format(designCase.FaceLoadFactor), "-", "User input / assumption");
            AppendRow(html, "Transverse contact load factor (KH-alpha)", Format(designCase.TransverseLoadFactor), "-", "User input / assumption");
            AppendRow(html, "Transverse bending load factor (KF-alpha)", Format(designCase.TransverseBendingLoadFactor), "-", "User input / assumption");
            AppendRow(html, "Composite contact surface factor", Format(designCase.ContactSurfaceFactor), "-", "User input / assumption");
            AppendRow(html, "Dynamic factor override (Kv)", Format(designCase.DynamicFactorOverride), "-", "User override; otherwise estimated from grade and speed");
            AppendRow(html, "Minimum pitting safety factor", Format(designCase.MinPittingSafety), "-", "User target");
            AppendRow(html, "Minimum bending safety factor", Format(designCase.MinBendingSafety), "-", "User target");
            html.AppendLine("</tbody></table>");
        }

        private static void AppendGeometry(StringBuilder html, GearAssembly assembly)
        {
            html.AppendLine("<h2>Geometry and materials</h2>");
            AppendTableStart(html, "Gear", "Identifier", "Type", "Teeth", "Module (mm)", "Pressure angle (deg)", "Face width (mm)", "Pitch diameter (mm)", "Helix angle (deg)",
                "ISO 1328 grade", "Material", "Strength source", "Elasticity source");
            foreach (var gear in assembly.Components)
            {
                var involute = gear as InvoluteGearComponent;
                var material = MaterialLibrary.Find(assembly, gear.MaterialId);
                AppendRow(html,
                    gear.Name,
                    gear.Id,
                    gear.TypeName,
                    gear.ToothCount.ToString(Invariant),
                    Format(gear.Module),
                    Format(gear.PressureAngleDeg),
                    Format(gear.FaceWidth),
                    Format(gear.PitchDiameter),
                    involute == null ? "-" : Format(involute.HelixAngleDeg),
                    gear.AccuracyGrade.ToString(Invariant),
                    material?.Name ?? "Not assigned or unknown",
                    material?.StrengthSource ?? "Not available",
                    material?.ElasticitySource ?? "Not available");
            }

            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Shaft", "Diameter (mm)", "Length (mm)", "Output share", "Mounted gears");
            foreach (var shaft in assembly.Shafts)
            {
                AppendRow(html, shaft.Id, Format(shaft.Diameter), shaft.Length > 0.0 ? Format(shaft.Length) : "Automatic", Format(shaft.OutputShare),
                    string.Join(", ", shaft.Mounts.Select(mount => mount.Component.Name)));
            }

            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Drive type", "Driver", "Driven", "Ratio / relationship");
            foreach (var relation in assembly.Relations)
            {
                AppendRow(html, relation.MeshType.ToString(), relation.Driver.Name, relation.Driven.Name,
                    relation.Result == null ? "Not solved" : Format(relation.Result.GearRatio));
            }

            foreach (var belt in assembly.Belts) AppendRow(html, "Timing belt", belt.Driver.Name, belt.Driven.Name, Format(belt.GearRatio));
            foreach (var chain in assembly.Chains) AppendRow(html, "Roller chain", chain.Driver.Name, chain.Driven.Name, Format(chain.GearRatio));
            html.AppendLine("</tbody></table>");
        }

        private static void AppendGearTrain(StringBuilder html, GearTrainReport report)
        {
            html.AppendLine("<h2>Gear-train speeds and ratios</h2>");
            if (report == null)
            {
                html.AppendLine("<p>Gear-train speed report is not available.</p>");
                return;
            }

            AppendTableStart(html, "Input shaft", "Input speed (rpm)", "Output shaft", "Overall ratio (input / output)");
            AppendRow(html, report.InputShaftId, Format(report.InputSpeedRpm), report.OutputShaftId ?? "-", Format(report.OverallRatio));
            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Gear", "Role", "Shaft", "Teeth", "Pitch diameter (mm)", "Speed (rpm)", "Pitch-line velocity (m/s)");
            foreach (var gear in report.Gears)
            {
                AppendRow(html, gear.GearId, gear.Role, gear.ShaftId, gear.Teeth.ToString(Invariant), Format(gear.PitchDiameter),
                    Format(gear.SpeedRpm), Format(gear.PitchLineVelocity));
            }

            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Driver", "Driven", "Tooth ratio", "Speed ratio", "Centre distance (mm)", "Working pressure angle (deg)", "Backlash (mm)", "Contact ratio",
                "Centre distance fixed");
            foreach (var stage in report.Stages)
            {
                AppendRow(html, stage.DriverId, stage.DrivenId, Format(stage.ToothRatio), Format(stage.SpeedRatio), Format(stage.CentreDistance),
                    Format(stage.WorkingPressureAngleDeg), Format(stage.WorkingBacklash), Format(stage.ContactRatio), stage.CentreDistanceFixed ? "Yes" : "No");
            }

            html.AppendLine("</tbody></table>");
        }

        private static void AppendPowerFlow(StringBuilder html, PowerFlowReport report)
        {
            html.AppendLine("<h2>Power flow</h2>");
            if (report == null)
            {
                html.AppendLine("<p>Power flow is not available.</p>");
                return;
            }

            AppendTableStart(html, "Input shaft", "Input power (kW)", "Input speed (rpm)", "Output power (kW)");
            AppendRow(html, report.InputShaftId, Format(report.InputPowerKw), Format(report.InputSpeedRpm), Format(report.OutputPowerKw));
            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Shaft", "Status", "Speed", "Speed unit", "Power (kW)", "Torque (N m)", "Force (N)", "Reason");
            foreach (var shaft in report.Shafts ?? Array.Empty<ShaftPowerRow>())
            {
                AppendRow(html, shaft.ShaftId, shaft.Status.ToString(), Format(shaft.Speed), shaft.SpeedUnit, Format(shaft.PowerKw),
                    Format(shaft.TorqueNm), Format(shaft.ForceN), shaft.Reason);
            }

            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Driver shaft", "Driven shaft", "Efficiency", "Input power (kW)", "Output power (kW)", "Status");
            foreach (var connection in report.Connections ?? Array.Empty<PowerFlowConnectionRow>())
            {
                AppendRow(html, connection.DriverShaftId, connection.DrivenShaftId, Format(connection.Efficiency),
                    Format(connection.InputPowerKw), Format(connection.OutputPowerKw), connection.Status.ToString());
            }

            html.AppendLine("</tbody></table>");
        }

        private static void AppendStrength(StringBuilder html, IReadOnlyList<GearPairRating> ratings)
        {
            html.AppendLine("<h2>Strength screening results</h2>");
            if (ratings == null || ratings.Count == 0)
            {
                html.AppendLine("<p>No strength results are available.</p>");
                return;
            }

            AppendTableStart(html, "Pair", "Status", "Tangential force (N)", "Contact stress (MPa)", "Pinion contact SF", "Wheel contact SF", "Pinion root stress (MPa)",
                "Wheel root stress (MPa)", "Pinion bending SF", "Wheel bending SF", "Governing gear", "Reason");
            foreach (var rating in ratings)
            {
                AppendRow(html, rating.PairName, rating.Status.ToString(), Format(rating.TangentialForceN), Format(rating.ContactStressMpa),
                    Format(rating.PinionContactSafetyFactor), Format(rating.WheelContactSafetyFactor), Format(rating.PinionRootStressMpa),
                    Format(rating.WheelRootStressMpa), Format(rating.PinionBendingSafetyFactor), Format(rating.WheelBendingSafetyFactor),
                    rating.GoverningGearId, rating.Reason);
            }

            html.AppendLine("</tbody></table>");
            AppendTableStart(html, "Pair", "Member", "Factor", "Value", "Units", "Origin / assumption");
            foreach (var rating in ratings)
            {
                foreach (var factor in rating.Factors)
                {
                    AppendRow(html, rating.PairName, factor.Member, factor.Symbol, Format(factor.Value), factor.Units, factor.Origin);
                }
            }

            html.AppendLine("</tbody></table>");
        }

        private static void AppendWarnings(StringBuilder html, CalculationReportData data)
        {
            var warnings = new List<string>();
            if (data.GearTrainReport?.Warnings != null) warnings.AddRange(data.GearTrainReport.Warnings);
            if (data.PowerFlowReport?.Warnings != null) warnings.AddRange(data.PowerFlowReport.Warnings);
            foreach (var rating in data.StrengthRatings.Where(rating => rating != null && rating.Status == GearPairRatingStatus.NotRated))
            {
                warnings.Add(rating.PairName + ": " + rating.Reason);
            }

            if (data.Assembly.DesignCase == null) warnings.Add("No load design case is saved; strength results are not calculated.");
            html.AppendLine("<h2>Warnings</h2>");
            if (warnings.Count == 0)
            {
                html.AppendLine("<p>None reported by the available calculations.</p>");
                return;
            }

            html.AppendLine("<ul>");
            foreach (var warning in warnings.Distinct()) html.AppendLine("<li>" + Encode(warning) + "</li>");
            html.AppendLine("</ul>");
        }

        private static void AppendAssumptions(StringBuilder html)
        {
            html.AppendLine("<h2>Assumptions and limitations</h2><ul>");
            html.AppendLine("<li>Strength ratings are screening estimates based on ISO 6336; they are not full ISO calculations, certification, or approval for manufacture.</li>");
            html.AppendLine(
                "<li>Review every displayed factor and its origin. Several load, material, surface, life, and manufacturing inputs are user supplied or simplified.</li>");
            html.AppendLine(
                "<li>The actual generated root profile, shaft and bearing behavior, lubrication, flank finish, and variable-load spectrum are not fully assessed.</li>");
            html.AppendLine("<li>Unsupported or indeterminate pairs are reported as not rated; an absent result is not a pass.</li>");
            html.AppendLine("</ul>");
        }

        private static void AppendTableStart(StringBuilder html, params string[] headers)
        {
            html.AppendLine("<table><thead><tr>");
            foreach (var header in headers) html.AppendLine("<th>" + Encode(header) + "</th>");
            html.AppendLine("</tr></thead><tbody>");
        }

        private static void AppendRow(StringBuilder html, params string[] cells)
        {
            html.AppendLine("<tr>");
            foreach (var cell in cells) html.AppendLine("<td>" + Encode(cell) + "</td>");
            html.AppendLine("</tr>");
        }

        private static string Format(double value) => value.ToString("0.###", Invariant);
        private static string Format(double? value) => value.HasValue ? Format(value.Value) : "Not available";
        private static string Optional(string value) => string.IsNullOrWhiteSpace(value) ? "Not provided" : value;
        private static string Encode(string value) => WebUtility.HtmlEncode(value ?? string.Empty);
    }
}