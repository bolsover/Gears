using System;
using System.Collections.Generic;
using Bolsover.Gears.Model;
using Bolsover.Gears.Model.Assemblies;

namespace Bolsover.Gears.Calculator.Alibre
{
    /// <summary>
    /// One cross section of the tooth space of a spiral, zerol or hypoid bevel gear, for a multi-section loft cut in Alibre.
    /// The section is the valley sketch of the straight bevel plan scaled about the cone apex (pointB) by <see cref="Scale"/> and turned
    /// about the gear axis (the X axis of the blank sketch) by <see cref="TwistRad"/>, which is what <see cref="BevelBlankProfile"/> does
    /// for the sections of the 3D model.
    /// </summary>
    public sealed class ToothSpaceSection
    {
        public ToothSpaceSection(double coneDistance, double scale, double twistRad, double planeOriginX, IReadOnlyList<ToothSketchFigure> figures, bool isExtension = false)
        {
            IsExtension = isExtension;
            ConeDistance = coneDistance;
            Scale = scale;
            TwistRad = twistRad;
            PlaneOriginX = planeOriginX;
            Figures = figures;
        }

        /// <summary>
        /// True for the section past the toe (towards the apex) that lets the flat end plane of the loft clear the conical toe face of the blank.
        /// </summary>
        public bool IsExtension { get; }

        /// <summary>Pitch cone distance of the section from the apex, mm.</summary>
        public double ConeDistance { get; }

        /// <summary>Scale about the apex: 1 at the heel and the toe scale (<see cref="BevelBlankProfile.ToeScale"/>) at the toe.</summary>
        public double Scale { get; }

        /// <summary>
        /// Angle (rad) by which the section is turned about the gear axis relative to the straight (untwisted) section, in the direction of
        /// the positive y axis of the valley sketch (the direction of the tooth angle of <see cref="BevelToothPoint"/>). Zero at the mean cone
        /// distance; its sign follows the hand in the blank frame.
        /// </summary>
        public double TwistRad { get; }

        /// <summary>
        /// X (Alibre units) where the plane of the untwisted section meets the gear axis: the back cone apex (pointC) scaled about the apex
        /// (pointB). The plane is that of the straight plan offset by this amount and inclined at the pitch cone angle.
        /// </summary>
        public double PlaneOriginX { get; }

        /// <summary>The closed valley sketch of the section in Alibre units, in the plane coordinates of the straight plan scaled by <see cref="Scale"/>.</summary>
        public IReadOnlyList<ToothSketchFigure> Figures { get; }
    }
}
