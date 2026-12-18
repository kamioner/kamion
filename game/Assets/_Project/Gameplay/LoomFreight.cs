using System;
using System.Collections.Generic;
using System.Numerics;

namespace Game.Gameplay
{
    public static class LoomFreight
    {
        public readonly struct Load
        {
            public readonly string Id;
            public readonly string WorkshopId;
            public readonly long Grams;
            public readonly long Metres;

            public Load(string id, string workshopId, long grams, long metres)
            {
                Id = id;
                WorkshopId = workshopId;
                Grams = grams;
                Metres = metres;
            }
        }

        public enum Outcome { Blocked, InvalidData, NoBasis, Allocated }

        // Each load is defined once. Repeated workshop IDs accumulate work.
        // Only Allocated carries shares, including workshops with zero work.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyDictionary<string, long> Shares)
            Split(CargoFit.Feature? declared, long costGrosze, IReadOnlyList<Load> loads)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, Outcome.Blocked, null);
            if (costGrosze < 0 || loads == null) return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var work = new SortedDictionary<string, BigInteger>(StringComparer.Ordinal);
            BigInteger total = 0;
            foreach (var load in loads)
            {
                if (!ValidId(load.Id) || !ValidId(load.WorkshopId) || !ids.Add(load.Id)
                    || load.Grams < 0 || load.Metres < 0)
                    return (fit, Outcome.InvalidData, null);

                BigInteger amount = (BigInteger)load.Grams * load.Metres;
                work.TryGetValue(load.WorkshopId, out var previous);
                work[load.WorkshopId] = previous + amount;
                total += amount;
            }
            if (total.IsZero) return (fit, Outcome.NoBasis, null);

            var shares = new SortedDictionary<string, long>(StringComparer.Ordinal);
            var ranking = new List<(string Id, BigInteger Remainder)>();
            long left = costGrosze;
            foreach (var pair in work)
            {
                // All fractions have the same denominator. Each quotient is at most costGrosze.
                long floor = (long)BigInteger.DivRem(pair.Value * costGrosze, total, out var remainder);
                shares.Add(pair.Key, floor);
                left -= floor;
                ranking.Add((pair.Key, remainder));
            }
            ranking.Sort((a, b) =>
            {
                int order = b.Remainder.CompareTo(a.Remainder);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });
            // The sum of discarded fractions is strictly smaller than the workshop count.
            for (int i = 0; i < left; i++) shares[ranking[i].Id]++;
            return (fit, Outcome.Allocated, shares);
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
