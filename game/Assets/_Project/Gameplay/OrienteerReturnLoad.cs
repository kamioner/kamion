using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class OrienteerReturnLoad
    {
        public readonly struct Pallet
        {
            public readonly string Id;
            public readonly long Grams;

            public Pallet(string id, long grams) => (Id, Grams) = (id, grams);
        }

        public readonly struct Stop
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Deliver;
            public readonly IReadOnlyList<Pallet> Returns;

            public Stop(string id, IReadOnlyList<string> deliver, IReadOnlyList<Pallet> returns)
                => (Id, Deliver, Returns) = (id, deliver, returns);
        }

        public enum Outcome { Completed, InvalidData, OverCapacity }
        [Flags]
        public enum Limit { None = 0, Slots = 1, Mass = 2 }

        public sealed class Result
        {
            public Outcome Status { get; }
            // Null for the initial load or when there is no failing stop.
            public string FailedStopId { get; }
            public int ExcessSlots { get; }
            public long ExcessGrams { get; }
            public Limit Exceeded => (ExcessSlots > 0 ? Limit.Slots : Limit.None)
                                   | (ExcessGrams > 0 ? Limit.Mass : Limit.None);
            public IReadOnlyList<string> LastPalletIds { get; }
            public int LastSlots => LastPalletIds.Count;
            public long LastGrams { get; }

            internal Result(Outcome status, Dictionary<string, long> load, long grams,
                string stopId = null, int excessSlots = 0, long excessGrams = 0)
            {
                Status = status;
                FailedStopId = stopId;
                ExcessSlots = excessSlots;
                ExcessGrams = excessGrams;
                LastGrams = grams;
                var ids = new List<string>(load.Keys);
                ids.Sort(StringComparer.Ordinal);
                LastPalletIds = ids.AsReadOnly();
            }
        }

        public static (CargoFit.Verdict Verdict, Result Operation) Check(
            CargoFit.Feature? declared, int maxSlots, long maxGrams,
            IReadOnlyList<Pallet> initial, IReadOnlyList<Stop> stops)
        {
            var verdict = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (verdict != CargoFit.Verdict.Compatible)
                return (verdict, null);

            var load = new Dictionary<string, long>(StringComparer.Ordinal);
            var invalid = new Result(Outcome.InvalidData, load, 0);
            if (maxSlots <= 0 || maxGrams <= 0 || initial == null || stops == null)
                return (verdict, invalid);

            var defined = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            long grams = 0;
            Result firstFailure = null;

            // A batch is indivisible. Keep simulating after failure to validate later references.
            bool LoadBatch(string stopId, IReadOnlyList<Pallet> batch)
            {
                if (batch.Count > int.MaxValue - load.Count) return false;
                long total = grams;
                foreach (var pallet in batch)
                {
                    if (!ValidId(pallet.Id) || !defined.Add(pallet.Id) ||
                        pallet.Grams <= 0 || pallet.Grams > long.MaxValue - total)
                        return false;
                    total += pallet.Grams;
                }

                int slotsOver = Math.Max(0, load.Count + batch.Count - maxSlots);
                long gramsOver = Math.Max(0L, total - maxGrams);
                if (firstFailure == null && (slotsOver > 0 || gramsOver > 0))
                    firstFailure = new Result(Outcome.OverCapacity, load, grams,
                        stopId, slotsOver, gramsOver);

                foreach (var pallet in batch) load.Add(pallet.Id, pallet.Grams);
                grams = total;
                return true;
            }

            if (!LoadBatch(null, initial)) return (verdict, invalid);
            foreach (var stop in stops)
            {
                if (!ValidId(stop.Id) || !visited.Add(stop.Id) ||
                    stop.Deliver == null || stop.Returns == null)
                    return (verdict, invalid);

                foreach (string id in stop.Deliver)
                {
                    if (!ValidId(id) || !load.TryGetValue(id, out long mass))
                        return (verdict, invalid);
                    load.Remove(id);
                    grams -= mass;
                }
                if (!LoadBatch(stop.Id, stop.Returns)) return (verdict, invalid);
            }
            return (verdict, firstFailure ?? new Result(Outcome.Completed, load, grams));
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
