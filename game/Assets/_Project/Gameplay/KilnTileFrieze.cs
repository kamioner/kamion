using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class KilnTileFrieze
    {
        public readonly struct Result
        {
            // Zero-based. Equal prefixes favor the smallest offset.
            public int Offset { get; }
            public int PrefixLength { get; }
            public int? MismatchIndex { get; }
            public bool Matches => !MismatchIndex.HasValue;

            internal Result(int offset, int prefixLength, int count)
            {
                Offset = offset;
                PrefixLength = prefixLength;
                MismatchIndex = prefixLength == count ? (int?)null : prefixLength;
            }
        }

        // Entries are occurrences, so repeated motif IDs are valid in both lists.
        public static (CargoFit.Verdict Status, Result? Comparison) Check(
            CargoFit.Feature? declared, IReadOnlyList<string> pattern, IReadOnlyList<string> delivery)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            Validate(pattern, nameof(pattern));
            Validate(delivery, nameof(delivery));

            // KMP: search for the delivery in a virtual repetition of the pattern.
            var fallback = new int[delivery.Count];
            for (int i = 1; i < delivery.Count; i++)
                fallback[i] = Advance(delivery[i], fallback[i - 1]);

            int matched = 0, best = 0, offset = 0;
            long limit = (long)pattern.Count + delivery.Count - 1;
            for (long i = 0; i < limit; i++)
            {
                matched = Advance(pattern[(int)(i % pattern.Count)], matched);
                if (matched <= best) continue;
                best = matched;
                offset = checked((int)(i + 1 - matched));
                if (best == delivery.Count) break;
            }
            return (status, new Result(offset, best, delivery.Count));

            int Advance(string motif, int length)
            {
                while (length > 0 && !StringComparer.Ordinal.Equals(delivery[length], motif))
                    length = fallback[length - 1];
                return StringComparer.Ordinal.Equals(delivery[length], motif) ? length + 1 : 0;
            }
        }

        private static void Validate(IReadOnlyList<string> motifs, string name)
        {
            if (motifs == null) throw new ArgumentNullException(name);
            if (motifs.Count <= 0) throw new ArgumentException("Expected at least one motif.", name);
            for (int i = 0; i < motifs.Count; i++)
                if (string.IsNullOrWhiteSpace(motifs[i]))
                    throw new ArgumentException($"Missing motif ID at index {i}.", name);
        }
    }
}
