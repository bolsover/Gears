using System;
using System.Collections.Generic;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>
    /// A gear fixed to a shaft at an axial offset, with a rotational (tooth) phase.
    /// </summary>
    public sealed class ShaftMount
    {
        public ShaftMount(GearComponent component, double axialOffset)
        {
            Component = component ?? throw new ArgumentNullException(nameof(component));
            AxialOffset = axialOffset;
        }

        public GearComponent Component { get; }

        /// <summary>The shaft carrying this gear; set when the gear is mounted.</summary>
        public Shaft Shaft { get; internal set; }

        /// <summary>Position of the gear's mid-plane along the shaft axis, measured from the shaft origin (mm).</summary>
        public double AxialOffset { get; set; }

        /// <summary>
        /// Fixed angular position of the gear on its shaft, relative to the shaft's rotation (radians).
        /// The mesh solver clocks a gear onto its shaft with this value when the shaft is already
        /// turned by an earlier relation (for example the second gear of a compound pair).
        /// </summary>
        public double PhaseOffsetRad { get; set; }

        /// <summary>
        /// Total rotation of the gear about the shaft axis (radians): the shaft rotation plus <see cref="PhaseOffsetRad"/>.
        /// Setting it changes <see cref="PhaseOffsetRad"/> so that the total matches the value.
        /// </summary>
        public double PhaseRad
        {
            get => (Shaft?.RotationRad ?? 0.0) + PhaseOffsetRad;
            set => PhaseOffsetRad = value - (Shaft?.RotationRad ?? 0.0);
        }

        /// <summary>Axial extent of the gear along the shaft axis (mm): from the lower to the upper face.</summary>
        public void GetAxialExtent(out double start, out double end)
        {
            var half = Component.FaceWidth / 2.0;
            start = AxialOffset - half;
            end = AxialOffset + half;
        }

        /// <summary>Axial extent of the whole gear body along the shaft axis (mm), including a hub outside the face width.</summary>
        public void GetBodyAxialExtent(out double start, out double end)
        {
            Component.GetBodyAxialExtent(out var lo, out var hi);
            start = AxialOffset + lo;
            end = AxialOffset + hi;
        }
    }
}
