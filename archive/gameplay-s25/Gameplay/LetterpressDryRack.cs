using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LetterpressDryRack
    {
        public enum Outcome { NoPlan, InvalidData, Infeasible, Planned }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly int PrintedMinute, DryingMinutes, Copies;

            public Batch(string id, int printedMinute, int dryingMinutes, int copies)
            {
                Id = id;
                PrintedMinute = printedMinute;
                DryingMinutes = dryingMinutes;
                Copies = copies;
            }
        }

        public readonly struct Pick
        {
            public readonly string BatchId;
            public readonly int Copies;

            internal Pick(string batchId, int copies)
            {
                BatchId = batchId;
                Copies = copies;
            }
        }

        // Simulation minutes are absolute. Pickup takes no extra time.
        public static (CargoFit.Verdict Fit, Outcome Status, int? DepartureMinute,
            IReadOnlyList<Pick> Picks) Plan(CargoFit.Feature? declared, IReadOnlyList<Batch> batches,
            int arrivalMinute, int deadlineMinute, int requiredCopies)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NoPlan, null, Array.Empty<Pick>());

            if (batches == null || arrivalMinute < 0 || deadlineMinute < 0 || requiredCopies <= 0)
                return (fit, Outcome.InvalidData, null, Array.Empty<Pick>());

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var available = new List<(int Ready, Batch Batch)>();
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.Copies <= 0 || batch.PrintedMinute < 0 || batch.DryingMinutes < 0 ||
                    batch.PrintedMinute > int.MaxValue - batch.DryingMinutes)
                    return (fit, Outcome.InvalidData, null, Array.Empty<Pick>());

                int ready = batch.PrintedMinute + batch.DryingMinutes;
                if (ready <= deadlineMinute)
                    available.Add((ready, batch));
            }

            if (arrivalMinute > deadlineMinute)
                return (fit, Outcome.Infeasible, null, Array.Empty<Pick>());

            available.Sort((a, b) =>
            {
                int order = a.Ready.CompareTo(b.Ready);
                return order != 0 ? order : string.CompareOrdinal(a.Batch.Id, b.Batch.Id);
            });

            // The first sufficient prefix determines the earliest possible departure.
            var picks = new List<Pick>();
            int remaining = requiredCopies;
            foreach (var item in available)
            {
                int take = Math.Min(remaining, item.Batch.Copies);
                picks.Add(new Pick(item.Batch.Id, take));
                remaining -= take;
                if (remaining == 0)
                    return (fit, Outcome.Planned, Math.Max(arrivalMinute, item.Ready), picks.AsReadOnly());
            }

            return (fit, Outcome.Infeasible, null, Array.Empty<Pick>());
        }
    }
}
