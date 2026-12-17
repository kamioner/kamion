using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class QuarryBin
    {
        public enum Outcome { Unknown, Incompatible, InvalidInput, NoSolution, Success }

        public readonly struct Bin
        {
            public readonly string Id;
            public readonly string Fraction;
            public readonly long StoredKg;
            public readonly long CapacityKg;
            public readonly long FromMinute;
            public readonly long UntilMinute;

            public Bin(string id, string fraction, long storedKg, long capacityKg,
                long fromMinute, long untilMinute)
            {
                Id = id;
                Fraction = fraction;
                StoredKg = storedKg;
                CapacityKg = capacityKg;
                FromMinute = fromMinute;
                UntilMinute = untilMinute;
            }
        }

        // All minutes use the same simulation epoch. A failed choice has no ID or remainder.
        public static (Outcome Status, string BinId, long? FreeKg) Choose(
            CargoFit.Feature? declared, string fraction, long loadKg, long minute, IReadOnlyList<Bin> bins)
        {
            var fit = CargoFit.Check(CargoFit.Feature.LooseBulk, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status == CargoFit.Verdict.Incompatible ? Outcome.Incompatible : Outcome.Unknown,
                    null, null);

            if (string.IsNullOrWhiteSpace(fraction) || loadKg <= 0 || minute < 0 || bins == null)
                return (Outcome.InvalidInput, null, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            string bestId = null;
            long bestFree = long.MaxValue;
            foreach (var bin in bins)
            {
                if (string.IsNullOrWhiteSpace(bin.Id) || !ids.Add(bin.Id) ||
                    bin.CapacityKg <= 0 || bin.StoredKg < 0 || bin.StoredKg > bin.CapacityKg ||
                    (bin.StoredKg > 0 && string.IsNullOrWhiteSpace(bin.Fraction)) ||
                    bin.FromMinute < 0 || bin.UntilMinute <= bin.FromMinute)
                    return (Outcome.InvalidInput, null, null);

                if (minute < bin.FromMinute || minute >= bin.UntilMinute ||
                    (bin.StoredKg > 0 && !string.Equals(bin.Fraction, fraction, StringComparison.Ordinal)))
                    continue;

                // Subtract only bounded, nonnegative masses to avoid overflowing stored + load.
                long available = bin.CapacityKg - bin.StoredKg;
                if (available < loadKg) continue;
                long free = available - loadKg;
                if (free < bestFree || (free == bestFree && string.CompareOrdinal(bin.Id, bestId) < 0))
                {
                    bestId = bin.Id;
                    bestFree = free;
                }
            }

            if (bestId == null) return (Outcome.NoSolution, null, null);
            return (Outcome.Success, bestId, bestFree);
        }
    }
}
