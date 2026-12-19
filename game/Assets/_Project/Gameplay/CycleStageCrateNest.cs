using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CycleStageCrateNest
    {
        public enum Outcome { Blocked, InvalidData, Infeasible, Planned }

        public readonly struct StackPlan
        {
            public readonly string TypeId;
            public readonly long StackCount;
            public readonly long LastHeightMm;

            internal StackPlan(string typeId, long stackCount, long lastHeightMm)
            {
                TypeId = typeId;
                StackCount = stackCount;
                LastHeightMm = lastHeightMm;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<StackPlan> Plan) Calculate(
            CargoFit.Feature? declared, long limitMm,
            IReadOnlyList<(string Id, long FirstMm, long IncrementMm)> definitions,
            IReadOnlyList<(string TypeId, long Count)> returns)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.Blocked, null);

            var invalid = (fit, Outcome.InvalidData, (IReadOnlyList<StackPlan>)null);
            if (limitMm <= 0 || definitions == null || returns == null)
                return invalid;

            var types = new Dictionary<string, (long FirstMm, long IncrementMm)>(StringComparer.Ordinal);
            foreach (var type in definitions)
            {
                if (string.IsNullOrWhiteSpace(type.Id) || type.FirstMm <= 0 ||
                    type.IncrementMm <= 0 || types.ContainsKey(type.Id))
                    return invalid;
                types.Add(type.Id, (type.FirstMm, type.IncrementMm));
            }

            var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (var batch in returns)
            {
                if (batch.TypeId == null || !types.ContainsKey(batch.TypeId) || batch.Count <= 0)
                    return invalid;
                totals.TryGetValue(batch.TypeId, out long previous);
                if (batch.Count > long.MaxValue - previous)
                    return invalid;
                totals[batch.TypeId] = previous + batch.Count;
            }

            var plan = new List<StackPlan>(totals.Count);
            foreach (var total in totals)
            {
                var type = types[total.Key];
                if (type.FirstMm > limitMm)
                    return (fit, Outcome.Infeasible, null);

                long capacity = 1 + (limitMm - type.FirstMm) / type.IncrementMm;
                // Reserve one crate for the last stack, even on an exact multiple.
                long preceding = total.Value - 1;
                long stacks = preceding / capacity + 1;
                long lastHeight = type.FirstMm + (preceding % capacity) * type.IncrementMm;
                plan.Add(new StackPlan(total.Key, stacks, lastHeight));
            }
            return (fit, Outcome.Planned, plan.AsReadOnly());
        }
    }
}
