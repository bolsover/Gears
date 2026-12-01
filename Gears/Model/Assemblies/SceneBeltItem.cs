using System.Collections.Generic;
using Bolsover.Gears.Calculator;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>One timing belt of a solved assembly with its outlines (world X/Y) and its world-space mesh.</summary>
    public sealed class SceneBeltItem
    {
        public SceneBeltItem(TimingBelt belt, List<List<GearPoint>> polylines, GearMesh3DBuilder.Mesh3D mesh)
        {
            Belt = belt;
            Polylines = polylines;
            Mesh = mesh;
        }

        public TimingBelt Belt { get; }
        public List<List<GearPoint>> Polylines { get; }
        public GearMesh3DBuilder.Mesh3D Mesh { get; }
    }
}
