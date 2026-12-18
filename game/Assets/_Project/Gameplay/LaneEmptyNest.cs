using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LaneEmptyNest
    {
        public enum Outcome { InvalidData, Infeasible, Success }

        public readonly struct Batch
        {
            public readonly string TypeId;
            public readonly int Count, HeightMm, StepMm;

            public Batch(string typeId, int count, int heightMm, int stepMm)
            {
                TypeId = typeId;
                Count = count;
                HeightMm = heightMm;
                StepMm = stepMm;
            }
        }

        public sealed class Plan
        {
            private readonly List<(Batch Batch, int Capacity)> groups;
            public long StackCount { get; }

            internal Plan(List<(Batch, int)> groups, long stackCount)
            {
                this.groups = groups;
                StackCount = stackCount;
            }

            // Expand only on demand, even when every container needs its own stack.
            public IEnumerable<(string TypeId, int Count, int HeightMm)> Stacks
            {
                get
                {
                    foreach (var group in groups)
                    {
                        var batch = group.Batch;
                        int remaining = batch.Count;
                        while (remaining > 0)
                        {
                            int count = Math.Min(remaining, group.Capacity);
                            int height = checked(batch.HeightMm + (count - 1) * batch.StepMm);
                            yield return (batch.TypeId, count, height);
                            remaining -= count;
                        }
                    }
                }
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Plan Result) Check(
            CargoFit.Feature? declared, IReadOnlyList<Batch> batches, int maxHeightMm, int maxPieces)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);
            if (batches == null || maxHeightMm <= 0 || maxPieces <= 0)
                return (fit, Outcome.InvalidData, null);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var groups = new List<(Batch, int)>();
            long total = 0;
            bool tooTall = false;
            foreach (var batch in batches)
            {
                if (string.IsNullOrWhiteSpace(batch.TypeId) || !ids.Add(batch.TypeId) ||
                    batch.Count <= 0 || batch.HeightMm <= 0 || batch.StepMm <= 0 ||
                    batch.StepMm > batch.HeightMm)
                    return (fit, Outcome.InvalidData, null);

                if (batch.HeightMm > maxHeightMm)
                {
                    tooTall = true;
                    continue; // Validate later definitions before reporting infeasibility.
                }

                // Separate types cannot share space. Filling each stack attains the lower bound.
                int capacity = Math.Min(maxPieces, 1 + (maxHeightMm - batch.HeightMm) / batch.StepMm);
                total = checked(total + 1 + (batch.Count - 1) / capacity);
                groups.Add((batch, capacity));
            }
            if (tooTall)
                return (fit, Outcome.Infeasible, null);
            return (fit, Outcome.Success, new Plan(groups, total));
        }
    }
}
