using System;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>
    /// A closed synchronous belt that runs round two pulleys on different, parallel shafts. Like a mesh relation it positions the driven
    /// pulley's shaft: <see cref="CentreDistance"/> from the driver's shaft along the line of centres at <see cref="CentreLineAngleDeg"/>,
    /// with the mid-planes of the two pulleys in line. Both pulleys turn the same way, the driven one at the ratio of the grooves.
    /// <para>
    /// The belt path is the pitch line: the open belt (external tangents) round the two pitch circles. The belt is drawn as a strip
    /// from the outside diameter of the pulleys outwards by the back thickness (belt thickness minus tooth height), with the HTD teeth
    /// on its pulley side: <see cref="BeltTeeth"/> teeth spaced evenly along the pitch line, each the negative of a pulley groove.
    /// </para>
    /// </summary>
    public sealed class TimingBelt
    {
        private double _efficiency = 1.0;

        public TimingBelt(string id, TimingPulleyComponent driver, TimingPulleyComponent driven, double centreDistance)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A belt requires a non-empty identifier.", nameof(id));
            Id = id;
            Name = id;
            Driver = driver ?? throw new ArgumentNullException(nameof(driver));
            Driven = driven ?? throw new ArgumentNullException(nameof(driven));
            if (ReferenceEquals(driver, driven)) throw new ArgumentException("A belt needs two different pulleys.");
            CentreDistance = centreDistance;
        }

        public string Id { get; }

        /// <summary>Display name; the identifier by default.</summary>
        public string Name { get; set; }

        /// <summary>The pulley that drives the belt.</summary>
        public TimingPulleyComponent Driver { get; }

        /// <summary>The pulley that the belt drives; its shaft is placed by the belt.</summary>
        public TimingPulleyComponent Driven { get; }

        /// <summary>Distance between the two shaft axes (mm).</summary>
        public double CentreDistance { get; set; }

        /// <summary>Direction of the line of centres in the driver shaft's XY plane, measured from its X axis (degrees).</summary>
        public double CentreLineAngleDeg { get; set; }

        /// <summary>The HTD profile for legacy HTD callers; null for other synchronous-belt families.</summary>
        public HtdProfile Profile => BeltProfile as HtdProfile;

        /// <summary>The profile shared by both pulleys.</summary>
        public TimingBeltProfile BeltProfile => Driver.BeltProfile;

        /// <summary>Width of the belt (mm): the narrower of the two pulleys, since a belt cannot be wider than its pulley.</summary>
        public double Width => Math.Min(Driver.FaceWidth, Driven.FaceWidth);

        /// <summary>Thickness of the belt back, outside the outside diameter of the pulleys (mm): belt thickness minus tooth height.</summary>
        public double BackThickness => BeltProfile.BackThickness;

        /// <summary>
        /// Smallest centre distance at which the two pulleys (flanges included) do not touch: half the sum of their largest diameters.
        /// </summary>
        public double MinimumCentreDistance => (Driver.FlangeDiameter + Driven.FlangeDiameter) / 2.0;

        /// <summary>Length of the belt along the pitch line for <see cref="CentreDistance"/> (mm).</summary>
        public double PitchPathLength => PathLength(CentreDistance);

        /// <summary>Number of belt teeth: the pitch path length divided by the pitch, rounded to the nearest whole tooth.</summary>
        public int BeltTeeth => (int)Math.Round(PitchPathLength / BeltProfile.Pitch);

        /// <summary>Pitch length of the belt as made (mm): <see cref="BeltTeeth"/> times the pitch.</summary>
        public double PitchLength => BeltTeeth * BeltProfile.Pitch;

        /// <summary>Reduction ratio (driver speed divided by driven speed): the number of grooves on the driven pulley over the driver.</summary>
        public double GearRatio => (double)Driven.Teeth / Driver.Teeth;

        /// <summary>Power efficiency of this belt drive (0 &lt; efficiency &lt;= 1); ideal by default.</summary>
        public double Efficiency
        {
            get => _efficiency;
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0.0 || value > 1.0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "A transmission efficiency must be greater than zero and at most one.");
                }

                _efficiency = value;
            }
        }

        /// <summary>Angle of the smaller pulley over which the belt wraps it, in degrees (a measure of how well the belt grips).</summary>
        public double SmallPulleyWrapDegrees
        {
            get
            {
                var small = Math.Min(Driver.PitchDiameter, Driven.PitchDiameter);
                var large = Math.Max(Driver.PitchDiameter, Driven.PitchDiameter);
                var alpha = Math.Asin(Math.Min(1.0, (large - small) / (2.0 * CentreDistance)));
                return (Math.PI - 2.0 * alpha) * 180.0 / Math.PI;
            }
        }

        /// <summary>The length of the open belt round two pitch circles at the given centre distance (mm).</summary>
        public double PathLength(double centreDistance)
        {
            var a = Driver.PitchDiameter;
            var b = Driven.PitchDiameter;
            var small = Math.Min(a, b);
            var large = Math.Max(a, b);
            var alpha = Math.Asin(Math.Max(-1.0, Math.Min(1.0, (large - small) / (2.0 * centreDistance))));
            return 2.0 * centreDistance * Math.Cos(alpha) + (Math.PI + 2.0 * alpha) * large / 2.0 + (Math.PI - 2.0 * alpha) * small / 2.0;
        }

        /// <summary>Throws <see cref="InvalidOperationException"/> when the belt cannot be drawn.</summary>
        public void Validate()
        {
            if (!string.Equals(Driver.BeltProfile.DisplayName, Driven.BeltProfile.DisplayName, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Belt '{Id}': pulleys '{Driver.Id}' ({Driver.BeltProfile.DisplayName}) and '{Driven.Id}' ({Driven.BeltProfile.DisplayName}) are for different belt profiles.");
            }

            if (CentreDistance <= MinimumCentreDistance)
            {
                throw new InvalidOperationException(
                    $"Belt '{Id}': the centre distance of {CentreDistance:0.###} mm must exceed {MinimumCentreDistance:0.###} mm so that the pulleys do not touch.");
            }
        }
    }
}
