using System;
using System.Collections.Generic;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Inputs and calculated results used to build a traceable HTML calculation report.</summary>
    public sealed class CalculationReportData
    {
        public CalculationReportData(GearAssembly assembly, GearTrainReport gearTrainReport, PowerFlowReport powerFlowReport,
            IReadOnlyList<GearPairRating> strengthRatings, string project, string author, string revision, string programVersion)
        {
            Assembly = assembly ?? throw new ArgumentNullException(nameof(assembly));
            GearTrainReport = gearTrainReport;
            PowerFlowReport = powerFlowReport;
            StrengthRatings = strengthRatings ?? Array.Empty<GearPairRating>();
            Project = project;
            Author = author;
            Revision = revision;
            ProgramVersion = programVersion;
        }

        public GearAssembly Assembly { get; }
        public GearTrainReport GearTrainReport { get; }
        public PowerFlowReport PowerFlowReport { get; }
        public IReadOnlyList<GearPairRating> StrengthRatings { get; }
        public string Project { get; }
        public string Author { get; }
        public string Revision { get; }
        public string ProgramVersion { get; }
    }
}