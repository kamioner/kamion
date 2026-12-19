using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ClockDialOrder
    {
        public enum Outcome { InvalidData, Cycle, Planned }

        // A missing outcome means CargoFit stopped the operation.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<string> Order) Plan(
            CargoFit.Feature? declared, IReadOnlyList<string> crates,
            IReadOnlyList<(string Before, string After)> rules)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<string>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, empty);
            if (crates == null || rules == null)
                return (fit, Outcome.InvalidData, empty);

            var pending = new Dictionary<string, int>(StringComparer.Ordinal);
            var successors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (string id in crates)
            {
                if (string.IsNullOrWhiteSpace(id) || pending.ContainsKey(id))
                    return (fit, Outcome.InvalidData, empty);
                pending.Add(id, 0);
                successors.Add(id, new List<string>());
            }

            // Repeated rules increment and release the same number of constraints.
            foreach (var (before, after) in rules)
            {
                if (before == null || after == null || !successors.TryGetValue(before, out var next)
                    || !pending.ContainsKey(after))
                    return (fit, Outcome.InvalidData, empty);
                next.Add(after);
                pending[after] = checked(pending[after] + 1);
            }

            var ready = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var entry in pending)
                if (entry.Value == 0) ready.Add(entry.Key);

            var order = new List<string>(pending.Count);
            while (ready.Count > 0)
            {
                string id = ready.Min;
                ready.Remove(id);
                order.Add(id);
                foreach (string next in successors[id])
                    if (--pending[next] == 0) ready.Add(next);
            }

            if (order.Count != pending.Count)
                return (fit, Outcome.Cycle, empty);
            return (fit, Outcome.Planned, order.AsReadOnly());
        }
    }
}
