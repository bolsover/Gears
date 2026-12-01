using System;
using System.Collections.Generic;
using Bolsover.Gears.Calculator;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>
    /// Geometry of a single gear component in its own local coordinate system
    /// (gear axis along Z, centre at the origin, face width centred on the Z = 0 mid-plane).
    /// </summary>
    public sealed class GearGeometry
    {
        public GearGeometry(
            AlibreGearGenerator.AlibreGearProfile profile,
            List<List<GearPoint>> polylines,
            GearMesh3DBuilder.Mesh3D mesh)
        {
            Profile = profile;
            Polylines = polylines ?? new List<List<GearPoint>>();
            Mesh = mesh ?? new GearMesh3DBuilder.Mesh3D();
        }

        /// <summary>The generated tooth profile segments and parameters.</summary>
        public AlibreGearGenerator.AlibreGearProfile Profile { get; }

        /// <summary>The 2D outline polylines in the gear plane.</summary>
        public List<List<GearPoint>> Polylines { get; }

        /// <summary>The 3D solid mesh.</summary>
        public GearMesh3DBuilder.Mesh3D Mesh { get; }
    }
}
