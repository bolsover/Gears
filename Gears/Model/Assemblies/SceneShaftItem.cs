using System.Collections.Generic;
using Bolsover.Gears.Calculator;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>
    /// One shaft of a solved assembly as a world-space cylinder mesh (7 decimal places).
    /// </summary>
    public sealed class SceneShaftItem
    {
        public SceneShaftItem(Shaft shaft, GearMesh3DBuilder.Mesh3D mesh)
        {
            Shaft = shaft;
            Mesh = mesh;
        }

        public Shaft Shaft { get; }
        public GearMesh3DBuilder.Mesh3D Mesh { get; }
    }
}
