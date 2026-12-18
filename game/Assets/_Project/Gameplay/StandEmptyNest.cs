using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class StandEmptyNest
    {
        public readonly struct Family
        {
            public readonly string Id;
            public readonly int Count, FirstMm, IncrementMm, Limit, ClearanceMm;

            public Family(string id, int count, int firstMm, int incrementMm, int limit, int clearanceMm)
            {
                Id = id;
                Count = count;
                FirstMm = firstMm;
                IncrementMm = incrementMm;
                Limit = limit;
                ClearanceMm = clearanceMm;
            }
        }

        public sealed class Plan
        {
            private readonly Family family;
            public string Id => family.Id;
            public int Capacity { get; }
            public int StackCount { get; }

            internal Plan(Family input)
            {
                family = input;
                int byHeight = 1 + (input.ClearanceMm - input.FirstMm) / input.IncrementMm;
                Capacity = Math.Min(input.Limit, byHeight);
                // Every stack except possibly the last reaches the tightest bound.
                StackCount = 1 + (input.Count - 1) / Capacity;
            }

            public (int Count, int HeightMm) StackAt(int index)
            {
                if (index < 0 || index >= StackCount)
                    throw new ArgumentOutOfRangeException(nameof(index));

                checked
                {
                    int count = Math.Min(Capacity, family.Count - index * Capacity);
                    return (count, family.FirstMm + (count - 1) * family.IncrementMm);
                }
            }
        }

        // Rejected cargo has no operation. For compatible cargo a null plan means
        // infeasibility. Invalid definitions throw even after an oversized family.
        public static (CargoFit.Verdict Verdict, IReadOnlyList<Plan> Plans) Calculate(
            CargoFit.Feature? declared, IReadOnlyList<Family> families)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (families == null) throw new ArgumentNullException(nameof(families));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var plans = new List<Plan>();
            bool feasible = true;
            foreach (var family in families)
            {
                if (string.IsNullOrWhiteSpace(family.Id) || !ids.Add(family.Id))
                    throw new ArgumentException("Missing or duplicate family ID.", nameof(families));
                if (family.Count <= 0 || family.FirstMm <= 0 || family.IncrementMm <= 0 ||
                    family.Limit <= 0 || family.ClearanceMm <= 0)
                    throw new ArgumentOutOfRangeException(nameof(families), family.Id);

                if (family.FirstMm > family.ClearanceMm) feasible = false;
                if (feasible) plans.Add(new Plan(family));
            }

            if (!feasible) return (fit.Status, null);
            plans.Sort((a, b) => StringComparer.Ordinal.Compare(a.Id, b.Id));
            return (fit.Status, plans.AsReadOnly());
        }
    }
}
