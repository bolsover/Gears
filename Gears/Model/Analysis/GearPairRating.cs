using System.Collections.Generic;
using System.Linq;

namespace Bolsover.Gears.Model.Analysis
{
    public enum GearPairRatingStatus
    {
        Pass,
        Marginal,
        Fail,
        NotRated
    }

    /// <summary>A named factor, its value, units, affected member, and source or assumption.</summary>
    public sealed class RatingFactor
    {
        public RatingFactor(string member, string symbol, double value, string units, string origin)
        {
            Member = member;
            Symbol = symbol;
            Value = value;
            Units = units;
            Origin = origin;
        }

        public string Member { get; }
        public string Symbol { get; }
        public double Value { get; }
        public string Units { get; }
        public string Origin { get; }
    }

    /// <summary>Contact and tooth-root screening results for one supported gear pair.</summary>
    public sealed class GearPairRating
    {
        public GearPairRating(string pairName, string pinionId, string wheelId, GearPairRatingStatus status, string reason,
            string governingGearId, double? tangentialForceN, double? contactStressMpa,
            double? pinionContactSafetyFactor, double? wheelContactSafetyFactor,
            double? pinionRootStressMpa, double? wheelRootStressMpa,
            double? pinionBendingSafetyFactor, double? wheelBendingSafetyFactor, IReadOnlyList<RatingFactor> factors)
        {
            PairName = pairName;
            PinionId = pinionId;
            WheelId = wheelId;
            Status = status;
            Reason = reason;
            GoverningGearId = governingGearId;
            TangentialForceN = tangentialForceN;
            ContactStressMpa = contactStressMpa;
            PinionContactSafetyFactor = pinionContactSafetyFactor;
            WheelContactSafetyFactor = wheelContactSafetyFactor;
            PinionRootStressMpa = pinionRootStressMpa;
            WheelRootStressMpa = wheelRootStressMpa;
            PinionBendingSafetyFactor = pinionBendingSafetyFactor;
            WheelBendingSafetyFactor = wheelBendingSafetyFactor;
            Factors = (factors ?? new RatingFactor[0]).ToArray();
        }

        public string PairName { get; }
        public string PinionId { get; }
        public string WheelId { get; }
        public GearPairRatingStatus Status { get; }
        public string Reason { get; }
        public string GoverningGearId { get; }
        public double? TangentialForceN { get; }
        public double? ContactStressMpa { get; }
        public double? PinionContactSafetyFactor { get; }
        public double? WheelContactSafetyFactor { get; }
        public double? PinionRootStressMpa { get; }
        public double? WheelRootStressMpa { get; }
        public double? PinionBendingSafetyFactor { get; }
        public double? WheelBendingSafetyFactor { get; }
        public IReadOnlyList<RatingFactor> Factors { get; }
    }
}
