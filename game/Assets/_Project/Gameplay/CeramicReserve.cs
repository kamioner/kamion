using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CeramicReserve
    {
        public enum Outcome { NotEvaluated, InvalidData, Shortage, Fulfilled }

        // Snapshot in whole cartons, including all earlier holds exactly once.
        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long StockCartons, BlockedCartons, RequiredReserveCartons, OrderedCartons;

            public Batch(string id, long stockCartons, long blockedCartons,
                long requiredReserveCartons, long orderedCartons)
            {
                Id = id;
                StockCartons = stockCartons;
                BlockedCartons = blockedCartons;
                RequiredReserveCartons = requiredReserveCartons;
                OrderedCartons = orderedCartons;
            }
        }

        public readonly struct Allocation
        {
            public readonly string Id;
            public readonly long ReservedCartons, ReserveShortfallCartons, FreeCartons,
                IssueCartons, OrderShortfallCartons;

            internal Allocation(Batch batch)
            {
                Id = batch.Id;
                // Bounded subtraction avoids summing demands that could exceed long.MaxValue.
                long available = batch.StockCartons - batch.BlockedCartons;
                ReservedCartons = Math.Min(available, batch.RequiredReserveCartons);
                ReserveShortfallCartons = batch.RequiredReserveCartons - ReservedCartons;
                FreeCartons = available - ReservedCartons;
                IssueCartons = Math.Min(FreeCartons, batch.OrderedCartons);
                OrderShortfallCartons = batch.OrderedCartons - IssueCartons;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Allocation> Rows)
            Evaluate(CargoFit.Feature? declared, IReadOnlyList<Batch> batches)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, Array.Empty<Allocation>());
            if (batches == null || batches.Count == 0)
                return (fit, Outcome.InvalidData, Array.Empty<Allocation>());

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new List<Allocation>(batches.Count);
            var status = Outcome.Fulfilled;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.StockCartons < 0 || batch.BlockedCartons < 0 ||
                    batch.BlockedCartons > batch.StockCartons ||
                    batch.RequiredReserveCartons < 0 || batch.OrderedCartons < 0)
                    return (fit, Outcome.InvalidData, Array.Empty<Allocation>());

                var row = new Allocation(batch);
                if (row.ReserveShortfallCartons > 0 || row.OrderShortfallCartons > 0)
                    status = Outcome.Shortage;
                rows.Add(row);
            }
            rows.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));
            return (fit, status, rows.AsReadOnly());
        }
    }
}
