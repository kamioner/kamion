using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrchardBranchOverlap
    {
        // One crown per pallet. Coordinates are distances from the trailer origin.
        public readonly struct Crown
        {
            public readonly string PalletId;
            public readonly long StartMm;
            public readonly long EndMm;

            public Crown(string palletId, long startMm, long endMm)
            {
                PalletId = palletId;
                StartMm = startMm;
                EndMm = endMm;
            }
        }

        public readonly struct Pair
        {
            public readonly string FirstId;
            public readonly string SecondId;
            public readonly long LengthMm;

            internal Pair(string firstId, string secondId, long lengthMm)
            {
                FirstId = firstId;
                SecondId = secondId;
                LengthMm = lengthMm;
            }
        }

        // Null pairs indicate a blocked operation. An empty list means no collision.
        public static (CargoFit.Verdict Status, IReadOnlyList<Pair> Pairs) Check(
            CargoFit.Feature? declared, IReadOnlyList<Crown> row)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (row == null) throw new ArgumentNullException(nameof(row));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var crowns = new List<Crown>();
            foreach (var crown in row)
            {
                if (string.IsNullOrWhiteSpace(crown.PalletId) || !ids.Add(crown.PalletId))
                    throw new ArgumentException("Expected unique, nonblank pallet IDs.", nameof(row));
                if (crown.StartMm < 0 || crown.EndMm <= crown.StartMm)
                    throw new ArgumentOutOfRangeException(nameof(row), "Expected 0 <= start < end.");
                crowns.Add(crown);
            }

            crowns.Sort((a, b) =>
            {
                int order = a.StartMm.CompareTo(b.StartMm);
                return order != 0 ? order : string.CompareOrdinal(a.PalletId, b.PalletId);
            });

            var pairs = new List<Pair>();
            for (int i = 0; i < crowns.Count; i++)
            {
                var first = crowns[i];
                for (int j = i + 1; j < crowns.Count; j++)
                {
                    var second = crowns[j];
                    // All later starts are at least this far along the trailer.
                    if (second.StartMm >= first.EndMm) break;
                    long length = Math.Min(first.EndMm, second.EndMm) - second.StartMm;
                    pairs.Add(new Pair(first.PalletId, second.PalletId, length));
                }
            }
            return (fit.Status, pairs.AsReadOnly());
        }
    }
}
