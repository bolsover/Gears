using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Bolsover.Gears.Model.Assemblies
{
    /// <summary>Dimensions and groove form shared by a synchronous belt and its matching pulley.</summary>
    public abstract class TimingBeltProfile
    {
        private GrooveProfile _groove;

        protected TimingBeltProfile(string family, string name, string standard, string partPrefix, double pitch,
            double pitchLineDifferential, double toothHeight, double beltToothHeight, double beltThickness,
            int minimumTeeth, double standardBeltWidth)
        {
            Family = family;
            Name = name;
            Standard = standard;
            PartPrefix = partPrefix;
            Pitch = pitch;
            PitchLineDifferential = pitchLineDifferential;
            ToothHeight = toothHeight;
            BeltToothHeight = beltToothHeight;
            BeltThickness = beltThickness;
            MinimumTeeth = minimumTeeth;
            StandardBeltWidth = standardBeltWidth;
        }

        public string Family { get; }
        public string Name { get; }
        public string DisplayName => Family + " " + Name;
        public string Standard { get; }
        public string PartPrefix { get; }
        public double Pitch { get; }
        public double PitchLineDifferential { get; }
        public double ToothHeight { get; }
        public double BeltToothHeight { get; }
        public double BeltThickness { get; }
        public int MinimumTeeth { get; }
        public double StandardBeltWidth { get; }
        public virtual double BackThickness => Math.Max(0.1, BeltThickness - BeltToothHeight);

        /// <summary>The pulley groove, represented as named sampled line and curve sections.</summary>
        public GrooveProfile Groove => _groove ?? (_groove = CreateGroove());

        protected abstract GrooveProfile CreateGroove();

        /// <summary>Pitch diameter for a pulley with <paramref name="teeth"/> grooves.</summary>
        public double PitchDiameter(int teeth) => teeth * Pitch / Math.PI;

        /// <summary>Outside diameter for a pulley with <paramref name="teeth"/> grooves.</summary>
        public double OutsideDiameter(int teeth) => PitchDiameter(teeth) - 2.0 * PitchLineDifferential;

        /// <summary>Diameter at the bottom of the pulley grooves.</summary>
        public double RootDiameter(int teeth) => OutsideDiameter(teeth) - 2.0 * ToothHeight;

        /// <summary>Creates a pulley using this belt profile and its default width.</summary>
        public virtual TimingPulleyComponent CreatePulley(string id)
        {
            return new TimingPulleyComponent(id) { BeltProfile = this, FaceWidth = StandardBeltWidth };
        }

        public override string ToString() => DisplayName;
    }

    public enum GrooveSectionKind
    {
        Line,
        Curve
    }

    /// <summary>A named, sampled half-groove segment. Adjacent sections share their endpoint.</summary>
    public sealed class GrooveSection
    {
        public GrooveSection(string name, GrooveSectionKind kind, IEnumerable<GearPoint> points)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A groove section needs a name.", nameof(name));
            if (points == null) throw new ArgumentNullException(nameof(points));
            Name = name;
            Kind = kind;
            Points = new ReadOnlyCollection<GearPoint>(points.ToList());
            if (Points.Count < 2) throw new ArgumentException("A groove section needs at least two points.", nameof(points));
        }

        public string Name { get; }
        public GrooveSectionKind Kind { get; }
        public IReadOnlyList<GearPoint> Points { get; }
    }

    /// <summary>The sampled half-groove and its mirrored, named full-groove sections.</summary>
    public sealed class GrooveProfile
    {
        public GrooveProfile(IEnumerable<GrooveSection> halfSections)
        {
            if (halfSections == null) throw new ArgumentNullException(nameof(halfSections));
            var half = halfSections.ToList();
            if (half.Count == 0) throw new ArgumentException("A groove needs at least one section.", nameof(halfSections));
            HalfSections = new ReadOnlyCollection<GrooveSection>(half);
            HalfPoints = new ReadOnlyCollection<GearPoint>(Flatten(half));

            var full = new List<GrooveSection>();
            for (var i = half.Count - 1; i >= 0; i--) full.Add(Mirror(half[i], true));
            for (var i = 0; i < half.Count; i++) full.Add(Mirror(half[i], false));
            FullSections = new ReadOnlyCollection<GrooveSection>(full);
            FullPoints = new ReadOnlyCollection<GearPoint>(Flatten(full));
        }

        public IReadOnlyList<GrooveSection> HalfSections { get; }
        public IReadOnlyList<GearPoint> HalfPoints { get; }
        public IReadOnlyList<GrooveSection> FullSections { get; }
        public IReadOnlyList<GearPoint> FullPoints { get; }

        private static List<GearPoint> Flatten(IReadOnlyList<GrooveSection> sections)
        {
            var points = new List<GearPoint>();
            foreach (var section in sections)
            {
                var start = points.Count == 0 ? 0 : 1;
                for (var i = start; i < section.Points.Count; i++) points.Add(section.Points[i]);
            }

            return points;
        }

        private static GrooveSection Mirror(GrooveSection section, bool left)
        {
            var points = left
                ? section.Points.Reverse().Select(point => new GearPoint(-point.X, point.Y))
                : section.Points;
            var side = left ? "Left" : "Right";
            return new GrooveSection(section.Name + side, section.Kind, points);
        }
    }

    /// <summary>Classical straight-sided synchronous-belt profiles from ISO 5294 and ISO 5296-1.</summary>
    public sealed class TrapezoidalBeltProfile : TimingBeltProfile
    {
        private readonly double _bottomWidth;
        private readonly double _bottomFilletRadius;
        private readonly double _halfFlankAngleDeg;
        private readonly double _tipRadius;

        private TrapezoidalBeltProfile(string name, double pitch, double pitchLineDifferential, double grooveDepth,
            double beltToothHeight, double beltThickness, int minimumTeeth, double width, double bottomWidth,
            double bottomFilletRadius, double halfFlankAngleDeg, double tipRadius)
            : base("Classical", name, "ISO 5294:1989 / ISO 5296-1:1989", "Classical", pitch,
                pitchLineDifferential, grooveDepth, beltToothHeight, beltThickness, minimumTeeth, width)
        {
            _bottomWidth = bottomWidth;
            _bottomFilletRadius = bottomFilletRadius;
            _halfFlankAngleDeg = halfFlankAngleDeg;
            _tipRadius = tipRadius;
        }

        private static readonly TrapezoidalBeltProfile[] ProfilesArray =
        {
            new TrapezoidalBeltProfile("MXL", 2.032, 0.254, 0.64, 0.61, 0.84, 10, 6.35, 0.61, 0.13, 25.0, 0.05),
            new TrapezoidalBeltProfile("XL", 5.080, 0.254, 1.40, 1.27, 1.32, 10, 9.652, 1.27, 0.25, 25.0, 0.10),
            new TrapezoidalBeltProfile("L", 9.525, 0.381, 2.13, 1.91, 3.05, 10, 19.05, 3.10, 0.53, 20.0, 0.13),
            new TrapezoidalBeltProfile("H", 12.700, 0.675, 2.59, 2.29, 4.19, 14, 38.10, 4.24, 1.04, 20.0, 0.13),
            new TrapezoidalBeltProfile("XH", 22.225, 1.397, 6.88, 5.84, 7.90, 18, 50.80, 7.59, 1.93, 20.0, 0.13),
            new TrapezoidalBeltProfile("XXH", 31.750, 1.524, 10.29, 6.99, 12.17, 18, 76.20, 11.61, 2.82, 20.0, 0.13)
        };

        public static IReadOnlyList<TrapezoidalBeltProfile> Profiles => ProfilesArray;
        public double BottomWidth => _bottomWidth;
        public double BottomFilletRadius => _bottomFilletRadius;
        public double HalfFlankAngleDeg => _halfFlankAngleDeg;
        public double TipRadius => _tipRadius;

        protected override GrooveProfile CreateGroove()
        {
            var phi = _halfFlankAngleDeg * Math.PI / 180.0;
            var bottom = new List<GearPoint>
            {
                new GearPoint(0.0, 0.0),
                new GearPoint(_bottomWidth / 2.0, 0.0)
            };
            var sections = new List<GrooveSection>
            {
                new GrooveSection("Bottom", GrooveSectionKind.Line, bottom)
            };

            var filletStart = bottom[bottom.Count - 1];
            var filletCenterU = _bottomWidth / 2.0;
            var filletCenterV = _bottomFilletRadius;
            var filletStartAngle = -Math.PI / 2.0;
            var filletEndAngle = -phi;
            var fillet = GrooveGeometry.SampleArc(filletCenterU, filletCenterV, _bottomFilletRadius,
                filletStartAngle, filletEndAngle - filletStartAngle, 4);
            fillet[0] = filletStart;
            sections.Add(new GrooveSection("BottomFillet", GrooveSectionKind.Curve, fillet));

            var flankAngle = Math.PI / 2.0 - phi;
            GrooveGeometry.AddFlankAndTopEdge(sections, fillet[fillet.Count - 1], flankAngle, ToothHeight, _tipRadius, 4);
            return new GrooveProfile(sections);
        }
    }

    /// <summary>Gates PowerGrip GT curvilinear synchronous-belt profiles.</summary>
    public sealed class GtBeltProfile : TimingBeltProfile
    {
        private readonly double _bottomRadius;
        private readonly double _flankRadius;
        private readonly double _edgeRadius;

        private GtBeltProfile(string name, double pitch, double toothHeight, double beltThickness,
            int minimumTeeth, double width, double bottomRadius, double flankRadius, double edgeRadius)
            : base("GT", name, "Gates PowerGrip GT", "Gt", pitch, 0.0, toothHeight, toothHeight,
                beltThickness, minimumTeeth, width)
        {
            _bottomRadius = bottomRadius;
            _flankRadius = flankRadius;
            _edgeRadius = edgeRadius;
        }

        private static readonly GtBeltProfile[] ProfilesArray =
        {
            new GtBeltProfile("2MR", 2.0, 0.71, 1.52, 10, 6.0, 0.24, 1.49, 0.20),
            new GtBeltProfile("3MR", 3.0, 1.12, 2.41, 12, 9.0, 0.36, 2.45, 0.30),
            new GtBeltProfile("5MR", 5.0, 1.92, 3.81, 14, 15.0, 0.60, 4.15, 0.50)
        };

        public static IReadOnlyList<GtBeltProfile> Profiles => ProfilesArray;
        public double BottomRadius => _bottomRadius;
        public double FlankRadius => _flankRadius;
        public double EdgeRadius => _edgeRadius;

        protected override GrooveProfile CreateGroove()
        {
            const double bottomAngle = 38.0 * Math.PI / 180.0;
            const double flankAngle = 65.0 * Math.PI / 180.0;
            var bottom = GrooveGeometry.SampleArc(0.0, _bottomRadius, _bottomRadius, -Math.PI / 2.0, bottomAngle, 6);
            var start = bottom[bottom.Count - 1];
            var centerU = start.X - Math.Sin(bottomAngle) * _flankRadius;
            var centerV = start.Y + Math.Cos(bottomAngle) * _flankRadius;
            var flankStartAngle = bottomAngle - Math.PI / 2.0;
            var flankArc = GrooveGeometry.SampleArc(centerU, centerV, _flankRadius, flankStartAngle,
                flankAngle - bottomAngle, 6);
            flankArc[0] = start;

            var sections = new List<GrooveSection>
            {
                new GrooveSection("Bottom", GrooveSectionKind.Curve, bottom),
                new GrooveSection("FlankArc", GrooveSectionKind.Curve, flankArc)
            };
            GrooveGeometry.AddFlankAndTopEdge(sections, flankArc[flankArc.Count - 1], flankAngle,
                ToothHeight, _edgeRadius, 4);
            return new GrooveProfile(sections);
        }
    }

    /// <summary>The catalogue used by the UI and assembly serializer.</summary>
    public static class TimingBeltProfiles
    {
        private static readonly IReadOnlyList<TimingBeltProfile> ProfilesArray = new ReadOnlyCollection<TimingBeltProfile>(
            HtdProfile.Profiles.Cast<TimingBeltProfile>()
                .Concat(TrapezoidalBeltProfile.Profiles)
                .Concat(GtBeltProfile.Profiles)
                .ToList());

        public static IReadOnlyList<TimingBeltProfile> All => ProfilesArray;

        public static IReadOnlyList<string> Families => new ReadOnlyCollection<string>(ProfilesArray.Select(profile => profile.Family)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList());

        public static TimingBeltProfile Find(string displayName)
        {
            return ProfilesArray.FirstOrDefault(profile => string.Equals(profile.DisplayName, displayName, StringComparison.OrdinalIgnoreCase));
        }

        public static TimingBeltProfile Find(string family, string name)
        {
            return ProfilesArray.FirstOrDefault(profile => string.Equals(profile.Family, family, StringComparison.OrdinalIgnoreCase)
                && string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }

    internal static class GrooveGeometry
    {
        internal static GrooveProfile CreateHtd(HtdProfile profile)
        {
            var theta0 = (90.0 - HtdProfile.FlankAngleDeg / 2.0) * Math.PI / 180.0;
            var bottom = new List<GearPoint>();
            for (var i = 0; i <= TimingPulleyComponent.BottomArcSteps; i++)
            {
                var theta = theta0 * i / TimingPulleyComponent.BottomArcSteps;
                bottom.Add(new GearPoint(profile.HeadRadius * Math.Sin(theta), profile.HeadRadius * (1.0 - Math.Cos(theta))));
            }

            var flankU = Math.Cos(theta0);
            var flankV = Math.Sin(theta0);
            var start = bottom[bottom.Count - 1];
            var flankLength = (profile.ToothHeight - start.Y) / flankV;
            var cornerU = start.X + flankLength * flankU;
            var downU = -flankU;
            var downV = -flankV;
            var alpha = Math.Acos(downU);
            var tangentHalf = Math.Tan(alpha / 2.0);
            var radius = Math.Min(profile.FootRadius, 0.9 * flankLength * tangentHalf);
            var tangentLength = radius / tangentHalf;
            var t1U = cornerU + tangentLength * downU;
            var t1V = profile.ToothHeight + tangentLength * downV;
            var t2U = cornerU + tangentLength;
            var t2V = profile.ToothHeight;
            var bisectU = downU + 1.0;
            var bisectV = downV;
            var bisectLength = Math.Sqrt(bisectU * bisectU + bisectV * bisectV);
            var centreDistance = radius / Math.Sin(alpha / 2.0);
            var centreU = cornerU + bisectU / bisectLength * centreDistance;
            var centreV = profile.ToothHeight + bisectV / bisectLength * centreDistance;
            var a1 = Math.Atan2(t1V - centreV, t1U - centreU);
            var a2 = Math.Atan2(t2V - centreV, t2U - centreU);
            var sweep = a2 - a1;
            while (sweep > Math.PI) sweep -= 2.0 * Math.PI;
            while (sweep <= -Math.PI) sweep += 2.0 * Math.PI;
            var edge = SampleArc(centreU, centreV, radius, a1, sweep, TimingPulleyComponent.EdgeArcSteps);
            edge[edge.Count - 1] = new GearPoint(edge[edge.Count - 1].X, profile.ToothHeight);
            var flank = new List<GearPoint> { bottom[bottom.Count - 1], edge[0] };
            return new GrooveProfile(new[]
            {
                new GrooveSection("Bottom", GrooveSectionKind.Curve, bottom),
                new GrooveSection("Flank", GrooveSectionKind.Line, flank),
                new GrooveSection("Edge", GrooveSectionKind.Curve, edge)
            });
        }

        internal static List<GearPoint> SampleArc(double centreU, double centreV, double radius,
            double startAngle, double sweep, int steps)
        {
            var points = new List<GearPoint>(steps + 1);
            for (var i = 0; i <= steps; i++)
            {
                var angle = startAngle + sweep * i / steps;
                points.Add(new GearPoint(centreU + radius * Math.Cos(angle), centreV + radius * Math.Sin(angle)));
            }

            return points;
        }

        internal static void AddFlankAndTopEdge(ICollection<GrooveSection> sections, GearPoint flankStart,
            double flankAngle, double depth, double edgeRadius, int edgeSteps)
        {
            var sin = Math.Sin(flankAngle);
            var cos = Math.Cos(flankAngle);
            var flankLength = (depth - flankStart.Y) / sin;
            if (flankLength <= 0.0) throw new InvalidOperationException("The pulley groove profile has invalid flank dimensions.");
            var cornerU = flankStart.X + flankLength * cos;
            var tangentHalf = Math.Tan(flankAngle / 2.0);
            var radius = Math.Min(edgeRadius, 0.9 * flankLength / tangentHalf);
            var tangentLength = radius * tangentHalf;
            var flankEnd = new GearPoint(cornerU - tangentLength * cos, depth - tangentLength * sin);
            var edgeEnd = new GearPoint(cornerU + tangentLength, depth);
            var centreU = edgeEnd.X;
            var centreV = depth - radius;
            var edgeStartAngle = Math.Atan2(flankEnd.Y - centreV, flankEnd.X - centreU);
            var edgeEndAngle = Math.PI / 2.0;
            var sweep = edgeEndAngle - edgeStartAngle;
            while (sweep > Math.PI) sweep -= 2.0 * Math.PI;
            while (sweep <= -Math.PI) sweep += 2.0 * Math.PI;

            sections.Add(new GrooveSection("Flank", GrooveSectionKind.Line,
                new[] { flankStart, flankEnd }));
            var edge = SampleArc(centreU, centreV, radius, edgeStartAngle, sweep, edgeSteps);
            edge[0] = flankEnd;
            edge[edge.Count - 1] = edgeEnd;
            sections.Add(new GrooveSection("Edge", GrooveSectionKind.Curve, edge));
        }
    }
}
