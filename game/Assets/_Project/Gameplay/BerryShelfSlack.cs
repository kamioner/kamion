using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryShelfSlack
    {
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long HarvestMinute, ShelfLifeMinutes, ServiceMinutes;

            public Batch(string id, long harvestMinute, long shelfLifeMinutes, long serviceMinutes)
            {
                Id = id;
                HarvestMinute = harvestMinute;
                ShelfLifeMinutes = shelfLifeMinutes;
                ServiceMinutes = serviceMinutes;
            }
        }

        public readonly struct Completion
        {
            public readonly string Id;
            public readonly long EndMinute, DeadlineMinute;
            public long SlackMinutes => DeadlineMinute - EndMinute;

            internal Completion(string id, long endMinute, long deadlineMinute)
            {
                Id = id;
                EndMinute = endMinute;
                DeadlineMinute = deadlineMinute;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Completion> Completions { get; }
            public Completion Critical { get; }
            public bool Feasible => Critical.SlackMinutes >= 0;
            public long MaxAdditionalDelayMinutes => Math.Max(0, Critical.SlackMinutes);
            public long MaxLatenessMinutes => Math.Max(0, -Critical.SlackMinutes);

            internal Plan(Completion[] completions, Completion critical)
            {
                Completions = Array.AsReadOnly(completions);
                Critical = critical;
            }
        }

        // Compatible with a null plan means invalid input. Late plans retain all completions.
        public static (CargoFit.Verdict Fit, Plan Schedule) Evaluate(
            CargoFit.Feature? declared, long arrivalMinute, IReadOnlyList<Batch> unloadOrder)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (arrivalMinute < 0 || unloadOrder == null || unloadOrder.Count == 0)
                return (fit.Status, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new Completion[unloadOrder.Count];
            long end = arrivalMinute;
            Completion critical = default;
            for (int i = 0; i < rows.Length; i++)
            {
                Batch batch = unloadOrder[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || batch.Id.Trim() != batch.Id || !ids.Add(batch.Id)
                    || batch.HarvestMinute < 0 || batch.HarvestMinute > arrivalMinute
                    || batch.ShelfLifeMinutes <= 0 || batch.ServiceMinutes <= 0
                    || batch.HarvestMinute > long.MaxValue - batch.ShelfLifeMinutes
                    || end > long.MaxValue - batch.ServiceMinutes)
                    return (fit.Status, null);

                end += batch.ServiceMinutes;
                var row = new Completion(batch.Id, end, batch.HarvestMinute + batch.ShelfLifeMinutes);
                rows[i] = row;
                if (i == 0 || row.SlackMinutes < critical.SlackMinutes ||
                    (row.SlackMinutes == critical.SlackMinutes && string.CompareOrdinal(row.Id, critical.Id) < 0))
                    critical = row;
            }
            return (fit.Status, new Plan(rows, critical));
        }
    }
}
