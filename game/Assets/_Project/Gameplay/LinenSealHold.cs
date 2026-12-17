using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LinenSealHold
    {
        public readonly struct Line
        {
            public readonly string KindId;
            public readonly int Pieces;

            public Line(string kindId, int pieces)
            {
                KindId = kindId;
                Pieces = pieces;
            }
        }

        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly string ExpectedSeal;
            public readonly string ReadSeal;
            public readonly IReadOnlyList<Line> Contents;

            public Pallet(string id, string expectedSeal, string readSeal, IReadOnlyList<Line> contents)
            {
                Id = id;
                ExpectedSeal = expectedSeal;
                ReadSeal = readSeal;
                Contents = contents;
            }
        }

        public readonly struct Totals
        {
            public readonly long Accepted;
            public readonly long Held;

            internal Totals(long accepted, long held)
            {
                Accepted = accepted;
                Held = held;
            }
        }

        // Invalid manifests throw only after the vehicle passes the cargo check.
        public static (CargoFit.Verdict Status, IReadOnlyDictionary<string, Totals> ByKind) Evaluate(
            CargoFit.Feature? declared, IReadOnlyList<Pallet> pallets)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var totals = new SortedDictionary<string, Totals>(StringComparer.Ordinal);
            if (status != CargoFit.Verdict.Compatible) return (status, totals);
            if (pallets == null) throw new ArgumentNullException(nameof(pallets));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var expected = new HashSet<string>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var repeated = new HashSet<string>(StringComparer.Ordinal);
            foreach (var pallet in pallets)
            {
                if (string.IsNullOrWhiteSpace(pallet.Id) || !ids.Add(pallet.Id))
                    throw new ArgumentException("Pallet IDs must be present and unique.", nameof(pallets));
                if (string.IsNullOrWhiteSpace(pallet.ExpectedSeal) || !expected.Add(pallet.ExpectedSeal))
                    throw new ArgumentException("Expected seals must be present and unique.", nameof(pallets));
                if (pallet.Contents == null || pallet.Contents.Count == 0)
                    throw new ArgumentException("A pallet must contain linen.", nameof(pallets));

                // Even a mismatched reading can invalidate an earlier match.
                if (!string.IsNullOrWhiteSpace(pallet.ReadSeal) && !seen.Add(pallet.ReadSeal))
                    repeated.Add(pallet.ReadSeal);
            }

            foreach (var pallet in pallets)
            {
                bool accept = string.Equals(pallet.ExpectedSeal, pallet.ReadSeal, StringComparison.Ordinal)
                    && !repeated.Contains(pallet.ReadSeal);
                foreach (var line in pallet.Contents)
                {
                    if (string.IsNullOrWhiteSpace(line.KindId))
                        throw new ArgumentException("A linen kind ID is required.", nameof(pallets));
                    if (line.Pieces <= 0)
                        throw new ArgumentOutOfRangeException(nameof(pallets), "Piece counts must be positive.");

                    totals.TryGetValue(line.KindId, out var sum);
                    totals[line.KindId] = accept
                        ? new Totals(checked(sum.Accepted + line.Pieces), sum.Held)
                        : new Totals(sum.Accepted, checked(sum.Held + line.Pieces));
                }
            }
            return (status, totals);
        }
    }
}
