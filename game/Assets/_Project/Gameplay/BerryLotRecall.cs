using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class BerryLotRecall
    {
        public enum Outcome { Success, InvalidData, Infeasible }

        public readonly struct Lot
        {
            public readonly string Id;
            public readonly IReadOnlyList<string> Parents;

            public Lot(string id, params string[] parents)
            {
                Id = id;
                Parents = parents;
            }
        }

        public readonly struct Delivery
        {
            public readonly string Id;
            public readonly long Minute;
            public readonly IReadOnlyList<string> Lots;

            public Delivery(string id, long minute, params string[] lots)
            {
                Id = id;
                Minute = minute;
                Lots = lots;
            }
        }

        // A valid history always has an answer, possibly empty. There is no plan to schedule.
        public static (CargoFit.Verdict Fit, Outcome? Status, IReadOnlyList<string> DeliveryIds) Trace(
            CargoFit.Feature? declared, string source, IReadOnlyList<Lot> lots,
            IReadOnlyList<Delivery> deliveries)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets | CargoFit.Feature.Refrigeration, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null, null);

            var invalid = (fit.Status, (Outcome?)Outcome.InvalidData, (IReadOnlyList<string>)null);
            if (!ValidId(source) || lots == null || deliveries == null) return invalid;

            var children = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var pending = new Dictionary<string, int>(StringComparer.Ordinal);
            var ready = new Queue<string>();
            foreach (var lot in lots)
            {
                if (!ValidId(lot.Id) || lot.Parents == null || children.ContainsKey(lot.Id))
                    return invalid;
                children.Add(lot.Id, new List<string>());
                pending.Add(lot.Id, lot.Parents.Count);
                if (lot.Parents.Count == 0) ready.Enqueue(lot.Id);
            }
            if (!children.ContainsKey(source)) return invalid;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var lot in lots)
            {
                seen.Clear();
                foreach (var parent in lot.Parents)
                {
                    if (parent == null || !children.TryGetValue(parent, out var next) || !seen.Add(parent))
                        return invalid;
                    next.Add(lot.Id);
                }
            }

            // Kahn's algorithm checks even disconnected components. Only descendants inherit the mark.
            var affected = new HashSet<string>(StringComparer.Ordinal) { source };
            int remaining = children.Count;
            while (ready.Count > 0)
            {
                string id = ready.Dequeue();
                remaining--;
                foreach (string child in children[id])
                {
                    if (affected.Contains(id)) affected.Add(child);
                    if (--pending[child] == 0) ready.Enqueue(child);
                }
            }
            if (remaining != 0) return invalid;

            var defined = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<string>();
            long previous = -1;
            int groupStart = 0;
            foreach (var delivery in deliveries)
            {
                if (!ValidId(delivery.Id) || !defined.Add(delivery.Id) || delivery.Minute < 0 ||
                    delivery.Minute < previous || delivery.Lots == null || delivery.Lots.Count == 0)
                    return invalid;

                if (delivery.Minute != previous)
                {
                    result.Sort(groupStart, result.Count - groupStart, StringComparer.Ordinal);
                    groupStart = result.Count;
                    previous = delivery.Minute;
                }

                bool matches = false;
                seen.Clear();
                foreach (string id in delivery.Lots)
                {
                    if (id == null || !children.ContainsKey(id) || !seen.Add(id)) return invalid;
                    matches |= affected.Contains(id);
                }
                if (matches) result.Add(delivery.Id);
            }
            result.Sort(groupStart, result.Count - groupStart, StringComparer.Ordinal);
            return (fit.Status, Outcome.Success, result.AsReadOnly());
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
