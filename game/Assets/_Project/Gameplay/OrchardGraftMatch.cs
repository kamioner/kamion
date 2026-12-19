using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardGraftMatch
    {
        public readonly struct Bundle
        {
            public readonly string Id;
            public readonly string VarietyId;
            public readonly string RootstockId;
            public readonly long Pieces;

            public Bundle(string id, string varietyId, string rootstockId, long pieces)
            {
                Id = id;
                VarietyId = varietyId;
                RootstockId = rootstockId;
                Pieces = pieces;
            }
        }

        public sealed class Result
        {
            public long MatchedPieces { get; }
            public IReadOnlyList<string> RejectedIds { get; }

            internal Result(long matchedPieces, List<string> rejectedIds)
            {
                MatchedPieces = matchedPieces;
                RejectedIds = rejectedIds.AsReadOnly();
            }
        }

        // The plot contract is an allowlist. An unlisted ID cannot match any pair.
        public static (CargoFit.Verdict Status, Result Match) Evaluate(
            CargoFit.Feature? declared,
            IReadOnlyList<(string VarietyId, string RootstockId)> allowed,
            IReadOnlyList<Bundle> bundles)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible) return (fit.Status, null);
            if (allowed == null) throw new ArgumentNullException(nameof(allowed));
            if (bundles == null) throw new ArgumentNullException(nameof(bundles));

            // String tuple equality compares both components ordinally.
            var pairs = new HashSet<(string, string)>();
            foreach (var pair in allowed)
            {
                if (InvalidId(pair.VarietyId) || InvalidId(pair.RootstockId) || !pairs.Add(pair))
                    throw new ArgumentException("Invalid or duplicate graft pair.", nameof(allowed));
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var rejected = new List<string>();
            long matched = 0;
            foreach (var bundle in bundles)
            {
                if (InvalidId(bundle.Id) || InvalidId(bundle.VarietyId) ||
                    InvalidId(bundle.RootstockId) || !seen.Add(bundle.Id))
                    throw new ArgumentException("Invalid ID or duplicate bundle.", nameof(bundles));
                if (bundle.Pieces <= 0)
                    throw new ArgumentOutOfRangeException(nameof(bundles), "Expected positive piece count.");

                if (pairs.Contains((bundle.VarietyId, bundle.RootstockId)))
                    matched = checked(matched + bundle.Pieces);
                else
                    rejected.Add(bundle.Id);
            }

            return (fit.Status, new Result(matched, rejected));
        }

        private static bool InvalidId(string id) => string.IsNullOrWhiteSpace(id) || id != id.Trim();
    }
}
