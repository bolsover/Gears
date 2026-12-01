using System;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>
    /// The kind of meshing between two gears. Planetary sets are modelled by <see cref="PlanetaryGearSet"/>.
    /// </summary>
    public enum MeshType
    {
        /// <summary>Spur or helical gears on parallel shafts (external-external or external-internal).</summary>
        Parallel,

        /// <summary>An involute pinion driving a straight rack (the rack is the driven component).</summary>
        Rack,

        /// <summary>Straight bevel gears (Tredgold approximation) on intersecting shafts.</summary>
        Bevel,

        /// <summary>A worm driving a worm wheel on crossed shafts.</summary>
        Worm,

        /// <summary>A cycloidal wheel and pinion on parallel shafts, at the sum of their pitch radii.</summary>
        Cycloidal,

        /// <summary>Helical gears on crossed (non-parallel) shafts. The gears may have different helix angles; the shaft angle is stored on the relation.</summary>
        CrossedHelical,

        /// <summary>Hypoid gears (spiral teeth on shafts that do not intersect); the offset between the shafts is stored on the relation.</summary>
        Hypoid
    }
}
