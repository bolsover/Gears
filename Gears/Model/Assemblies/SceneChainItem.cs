using System.Collections.Generic;
using Bolsover.Gears.Calculator;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>One roller chain of a solved assembly with its outlines (world X/Y) and its world-space mesh.</summary>
    public sealed class SceneChainItem
    {
        public SceneChainItem(RollerChain chain, List<List<GearPoint>> polylines, GearMesh3DBuilder.Mesh3D mesh)
        {
            Chain = chain;
            Polylines = polylines;
            Mesh = mesh;
        }

        public RollerChain Chain { get; }
        public List<List<GearPoint>> Polylines { get; }
        public GearMesh3DBuilder.Mesh3D Mesh { get; }
    }
}
