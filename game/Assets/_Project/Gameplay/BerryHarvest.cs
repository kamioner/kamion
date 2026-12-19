using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryHarvest
    {
        public readonly struct Harvest
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly long Crates;

            public Harvest(string id, long minute, long crates)
            {
                Id = id;
                Minute = minute;
                Crates = crates;
            }
        }

        public enum Outcome { Unknown, Incompatible, InvalidData, Shortage, Ready }

        public readonly struct Result
        {
            public readonly Outcome Status;
            public readonly IReadOnlyList<CargoFit.Feature> Missing;
            public readonly long? ReadyMinute;
            public readonly long? SurplusCrates;
            public readonly long? ShortageCrates;

            internal Result(Outcome status, IReadOnlyList<CargoFit.Feature> missing,
                long? readyMinute = null, long? surplusCrates = null, long? shortageCrates = null)
            {
                Status = status;
                Missing = missing;
                ReadyMinute = readyMinute;
                SurplusCrates = surplusCrates;
                ShortageCrates = shortageCrates;
            }
        }

        // Minutes since simulation start. Each ID identifies one positive increment.
        public static Result Evaluate(CargoFit.Feature? declared, long orderedPallets,
            long cratesPerPallet, IReadOnlyList<Harvest> forecast)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Refrigeration | CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return new Result(Outcome.Unknown, fit.Missing);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return new Result(Outcome.Incompatible, fit.Missing);

            var invalid = new Result(Outcome.InvalidData, fit.Missing);
            if (forecast == null || orderedPallets <= 0 || cratesPerPallet <= 0 ||
                orderedPallets > long.MaxValue / cratesPerPallet)
                return invalid;

            // Validate even the tail after a possible pickup.
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var events = new List<Harvest>(forecast.Count);
            long total = 0;
            foreach (var item in forecast)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || item.Id != item.Id.Trim() ||
                    !ids.Add(item.Id) || item.Minute < 0 || item.Crates <= 0 ||
                    item.Crates > long.MaxValue - total)
                    return invalid;
                total += item.Crates;
                events.Add(item);
            }

            long target = orderedPallets * cratesPerPallet;
            if (total < target)
                return new Result(Outcome.Shortage, fit.Missing, shortageCrates: target - total);

            events.Sort((a, b) => a.Minute != b.Minute
                ? a.Minute.CompareTo(b.Minute) : string.CompareOrdinal(a.Id, b.Id));

            long collected = 0;
            for (int i = 0; i < events.Count; i++)
            {
                collected += events[i].Crates;
                if (collected >= target &&
                    (i + 1 == events.Count || events[i + 1].Minute != events[i].Minute))
                    return new Result(Outcome.Ready, fit.Missing, events[i].Minute, collected - target);
            }

            throw new InvalidOperationException("Validated harvest total did not reach the target.");
        }
    }
}
