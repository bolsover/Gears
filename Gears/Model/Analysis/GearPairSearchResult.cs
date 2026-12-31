using System.Collections.Generic;
using System.Linq;

namespace Bolsover.Gears.Model.Analysis
{
    /// <summary>Ranked candidates and the limits that rejected other designs during a pair search.</summary>
    public sealed class GearPairSearchResult
    {
        internal GearPairSearchResult(IReadOnlyList<GearPairCandidate> candidates, IReadOnlyDictionary<string, int> rejectionCounts)
        {
            Candidates = candidates;
            RejectionCounts = rejectionCounts;
        }

        public IReadOnlyList<GearPairCandidate> Candidates { get; }
        public IReadOnlyDictionary<string, int> RejectionCounts { get; }
        public bool HasCandidates => Candidates.Count > 0;

        /// <summary>Human-readable rejection counts, ordered from most frequent to least frequent.</summary>
        public IReadOnlyList<string> RejectionSummary
            => RejectionCounts.OrderByDescending(row => row.Value).ThenBy(row => row.Key)
                .Select(row => row.Key + ": " + row.Value).ToArray();
    }
}
