using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ParquetPairs
    {
        public enum Status { Unknown, Incompatible, InvalidData, InsufficientPairs, Complete }

        public readonly struct Batch
        {
            public readonly string Id;
            public readonly long Left, Right;

            public Batch(string id, long left, long right)
            {
                Id = id;
                Left = left;
                Right = right;
            }
        }

        public readonly struct Allocation
        {
            public readonly string Id;
            public readonly long AvailablePairs, AssignedPairs, LeftRemaining, RightRemaining;

            internal Allocation(Batch batch, long needed)
            {
                Id = batch.Id;
                AvailablePairs = Math.Min(batch.Left, batch.Right);
                AssignedPairs = Math.Min(needed, AvailablePairs);
                LeftRemaining = batch.Left - AssignedPairs;
                RightRemaining = batch.Right - AssignedPairs;
            }
        }

        // One batch per delivery, in input order. A shortage retains the partial allocation.
        public static (Status Outcome, IReadOnlyList<Allocation> Rows, long MissingPairs) Plan(
            CargoFit.Feature? declared, long requestedPairs, IReadOnlyList<Batch> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status == CargoFit.Verdict.Unknown)
                return (Status.Unknown, Array.Empty<Allocation>(), 0);
            if (fit.Status == CargoFit.Verdict.Incompatible)
                return (Status.Incompatible, Array.Empty<Allocation>(), 0);
            if (requestedPairs < 0 || deliveries == null)
                return (Status.InvalidData, Array.Empty<Allocation>(), 0);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var rows = new Allocation[deliveries.Count];
            // Subtract bounded quantities only. Total stock may exceed Int64.MaxValue.
            long missing = requestedPairs;
            for (int i = 0; i < rows.Length; i++)
            {
                Batch batch = deliveries[i];
                if (string.IsNullOrWhiteSpace(batch.Id) || !ids.Add(batch.Id) ||
                    batch.Left < 0 || batch.Right < 0)
                    return (Status.InvalidData, Array.Empty<Allocation>(), 0);

                rows[i] = new Allocation(batch, missing);
                missing -= rows[i].AssignedPairs;
            }

            return (missing == 0 ? Status.Complete : Status.InsufficientPairs, rows, missing);
        }
    }
}
