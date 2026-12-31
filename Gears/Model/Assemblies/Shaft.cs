using System;
using System.Collections.Generic;

namespace Bolsover.Gears.Model.Assemblies
{

    /// <summary>
    /// A shaft with a placement in the assembly and an ordered list of gears mounted on it.
    /// </summary>
    public sealed class Shaft
    {
        private readonly List<ShaftMount> _mounts = new List<ShaftMount>();
        private Placement3D _placement;
        private double _outputShare = 1.0;

        public Shaft(string id, Placement3D placement = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A shaft requires a non-empty identifier.", nameof(id));
            }

            Id = id;
            _placement = placement ?? Placement3D.Identity;
        }

        public string Id { get; }

        /// <summary>Shaft diameter (mm), used for display and for the shaft mesh.</summary>
        public double Diameter { get; set; } = 10.0;

        /// <summary>
        /// Shaft length (mm). Zero means automatic: the shaft spans all mounted gears plus <see cref="EndMargin"/> at each end.
        /// </summary>
        public double Length { get; set; }

        /// <summary>Extra shaft length beyond the outermost gear faces when <see cref="Length"/> is automatic (mm).</summary>
        public double EndMargin { get; set; } = 10.0;

        /// <summary>Relative share of the total output power assigned to this output shaft; output shares are normalized.</summary>
        public double OutputShare
        {
            get => _outputShare;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "An output share must be a finite, non-negative number.");
                }

                _outputShare = value;
            }
        }

        /// <summary>
        /// Rotation of the whole shaft about its axis (radians). For the first shaft of an assembly this is the input angle
        /// (set it to animate the train); for every other shaft it is solved from the meshing relations.
        /// </summary>
        public double RotationRad { get; set; }

        /// <summary>Computes the shaft's axial start and end (mm, from the shaft origin) honouring <see cref="Length"/>.</summary>
        public void GetAxialSpan(out double start, out double end)
        {
            if (_mounts.Count == 0)
            {
                start = 0.0;
                end = Length > 0 ? Length : 2.0 * EndMargin;
                return;
            }

            var min = double.MaxValue;
            var max = double.MinValue;
            foreach (var mount in _mounts)
            {
                mount.GetBodyAxialExtent(out var s, out var e);
                if (s < min) min = s;
                if (e > max) max = e;
            }

            if (Length > 0)
            {
                var centre = (min + max) / 2.0;
                start = centre - Length / 2.0;
                end = centre + Length / 2.0;
            }
            else
            {
                start = min - EndMargin;
                end = max + EndMargin;
            }
        }

        public Placement3D Placement
        {
            get => _placement;
            set => _placement = value ?? throw new ArgumentNullException(nameof(value));
        }

        public IReadOnlyList<ShaftMount> Mounts => _mounts;

        /// <summary>Mounts a gear on this shaft at the given axial offset.</summary>
        public ShaftMount Mount(GearComponent component, double axialOffset = 0.0)
        {
            if (component == null) throw new ArgumentNullException(nameof(component));
            foreach (var existing in _mounts)
            {
                if (ReferenceEquals(existing.Component, component))
                {
                    throw new InvalidOperationException($"Gear '{component.Id}' is already mounted on shaft '{Id}'.");
                }
            }

            var mount = new ShaftMount(component, axialOffset) { Shaft = this };
            component.CarrierShaft = this;
            _mounts.Add(mount);
            return mount;
        }

        /// <summary>Removes a gear from this shaft. Returns false when it was not mounted here.</summary>
        public bool Unmount(GearComponent component)
        {
            for (var i = 0; i < _mounts.Count; i++)
            {
                if (!ReferenceEquals(_mounts[i].Component, component)) continue;
                _mounts[i].Shaft = null;
                if (ReferenceEquals(component.CarrierShaft, this)) component.CarrierShaft = null;
                _mounts.RemoveAt(i);
                return true;
            }

            return false;
        }
    }
}
