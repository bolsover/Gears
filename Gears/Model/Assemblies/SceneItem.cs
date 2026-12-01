using System.Collections.Generic;
using Bolsover.Gears.Calculator;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>
    /// One gear of a solved assembly with its outline and mesh expressed in world coordinates.
    /// </summary>
    public sealed class SceneItem
    {
        public SceneItem(
            GearComponent component,
            Shaft shaft,
            Transform3D localToWorld,
            List<List<GearPoint>> polylines,
            GearMesh3DBuilder.Mesh3D mesh)
        {
            Component = component;
            Shaft = shaft;
            LocalToWorld = localToWorld;
            Polylines = polylines;
            Mesh = mesh;
        }

        public GearComponent Component { get; }
        public Shaft Shaft { get; }

        /// <summary>Transform that was applied to the component's local geometry.</summary>
        public Transform3D LocalToWorld { get; }

        /// <summary>World X/Y coordinates of the outline (the projection onto the world XY plane), 7 decimal places.</summary>
        public List<List<GearPoint>> Polylines { get; }

        /// <summary>World-space mesh, 7 decimal places. Kept per component so it can be coloured, picked or hidden.</summary>
        public GearMesh3DBuilder.Mesh3D Mesh { get; }
    }
}
