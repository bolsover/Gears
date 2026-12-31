using Bolsover.Gears.Model.Analysis;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Analysis
{
    /// <summary>Assembly state required to rate one solved parallel-axis gear mesh.</summary>
    public sealed class GearPairRatingInput
    {
        public GearPairRatingInput(GearAssembly assembly, GearMeshRelation relation, PowerFlowReport powerFlow, DesignCase designCase)
        {
            Assembly = assembly;
            Relation = relation;
            PowerFlow = powerFlow;
            DesignCase = designCase;
        }

        public GearAssembly Assembly { get; }
        public GearMeshRelation Relation { get; }
        public PowerFlowReport PowerFlow { get; }
        public DesignCase DesignCase { get; }
    }
}
