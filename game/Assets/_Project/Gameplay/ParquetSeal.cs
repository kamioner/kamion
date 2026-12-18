using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetSeal
    {
        public readonly struct Pair
        {
            public readonly string PalletId;
            public readonly string SealId;

            public Pair(string palletId, string sealId)
            {
                PalletId = palletId;
                SealId = sealId;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<string> Matched { get; }
            public IReadOnlyList<string> Missing { get; }
            public IReadOnlyList<string> Foreign { get; }
            public IReadOnlyList<string> Review { get; }

            internal Plan(List<string> matched, List<string> missing,
                List<string> foreign, List<string> review)
            {
                Matched = matched.AsReadOnly();
                Missing = missing.AsReadOnly();
                Foreign = foreign.AsReadOnly();
                Review = review.AsReadOnly();
            }
        }

        // Scans are already chronological. Keep first appearance even after a later conflict.
        // Pallets without events follow in ordinal order. Invalid data throws ArgumentException.
        public static (CargoFit.Verdict Status, Plan Plan) Check(CargoFit.Feature? declared,
            IReadOnlyList<Pair> manifest, IReadOnlyList<Pair> scans)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);
            if (manifest == null) throw new ArgumentNullException(nameof(manifest));
            if (scans == null) throw new ArgumentNullException(nameof(scans));

            var expected = new HashSet<string>(StringComparer.Ordinal);
            var scanned = new HashSet<string>(StringComparer.Ordinal);
            var firstSeal = new Dictionary<string, string>(StringComparer.Ordinal);
            var firstOwner = new Dictionary<string, string>(StringComparer.Ordinal);
            var conflicts = new HashSet<string>(StringComparer.Ordinal);
            var order = new List<string>();

            // Both the manifest and scans claim ownership. Record every seal, including
            // conflicting ones, so a later reuse also flags its new owner.
            void Register(Pair pair, string source)
            {
                if (string.IsNullOrWhiteSpace(pair.PalletId) || string.IsNullOrWhiteSpace(pair.SealId))
                    throw new ArgumentException("Pallet and seal IDs are required.", source);

                if (firstSeal.TryGetValue(pair.PalletId, out string seal))
                {
                    if (seal != pair.SealId) conflicts.Add(pair.PalletId);
                }
                else firstSeal.Add(pair.PalletId, pair.SealId);

                if (firstOwner.TryGetValue(pair.SealId, out string owner))
                {
                    if (owner != pair.PalletId)
                    {
                        conflicts.Add(owner);
                        conflicts.Add(pair.PalletId);
                    }
                }
                else firstOwner.Add(pair.SealId, pair.PalletId);
            }

            foreach (var pair in manifest)
            {
                Register(pair, nameof(manifest));
                if (!expected.Add(pair.PalletId))
                    throw new ArgumentException("Duplicate pallet definition.", nameof(manifest));
            }
            foreach (var pair in scans)
            {
                Register(pair, nameof(scans));
                if (scanned.Add(pair.PalletId)) order.Add(pair.PalletId);
            }

            var unseen = new List<string>();
            foreach (string id in expected)
                if (!scanned.Contains(id)) unseen.Add(id);
            unseen.Sort(StringComparer.Ordinal);

            var matched = new List<string>();
            var missing = new List<string>();
            var foreign = new List<string>();
            var review = new List<string>();
            void Classify(string id)
            {
                if (conflicts.Contains(id)) review.Add(id);
                else if (!scanned.Contains(id)) missing.Add(id);
                else if (!expected.Contains(id)) foreign.Add(id);
                else matched.Add(id);
            }
            foreach (string id in order) Classify(id);
            foreach (string id in unseen) Classify(id);
            return (status, new Plan(matched, missing, foreign, review));
        }
    }
}
