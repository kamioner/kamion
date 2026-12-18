using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PipeBayOrder
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly string StopId;

            public Crate(string id, string stopId)
            {
                Id = id;
                StopId = stopId;
            }
        }

        public readonly struct Row
        {
            public readonly string Id;
            public readonly IReadOnlyList<Crate> FromDoor;

            public Row(string id, IReadOnlyList<Crate> fromDoor)
            {
                Id = id;
                FromDoor = fromDoor;
            }
        }

        public enum Outcome { InvalidData, Infeasible, Ready }

        public sealed class Plan
        {
            public IReadOnlyList<string> TemporaryIds { get; }
            public IReadOnlyList<string> DeliveryIds { get; }
            public IReadOnlyList<Crate> Extractions { get; }
            public long FinishMinute { get; }

            internal Plan(List<string> temporary, List<string> delivery, List<Crate> extractions, long finish)
            {
                TemporaryIds = temporary.AsReadOnly();
                DeliveryIds = delivery.AsReadOnly();
                Extractions = extractions.AsReadOnly();
                FinishMinute = finish;
            }
        }

        private static bool ValidId(string id) =>
            !string.IsNullOrWhiteSpace(id) && id == id.Trim();

        // Independent rows tie by ordinal ID. Each extraction takes one scenario-defined
        // interval. The operation ends at delivery, before loading temporary crates back.
        public static (CargoFit.Verdict Fit, Outcome? Status, Plan Result) Evaluate(
            CargoFit.Feature? declared, string stopId, IReadOnlyList<Row> rows,
            int temporarySlots, long startMinute, long endMinute, long minutesPerCrate)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, null, null);

            if (!ValidId(stopId) || rows == null || temporarySlots < 0 ||
                startMinute < 0 || endMinute <= startMinute || minutesPerCrate <= 0)
                return (fit, Outcome.InvalidData, null);

            var ordered = new SortedDictionary<string, IReadOnlyList<Crate>>(StringComparer.Ordinal);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rows)
            {
                if (!ValidId(row.Id) || row.FromDoor == null || ordered.ContainsKey(row.Id))
                    return (fit, Outcome.InvalidData, null);
                ordered.Add(row.Id, row.FromDoor);
            }

            var extractions = new List<Crate>();
            var temporary = new List<string>();
            var delivery = new List<string>();
            foreach (var crates in ordered.Values)
            {
                int last = -1;
                for (int i = 0; i < crates.Count; i++)
                {
                    var crate = crates[i];
                    if (!ValidId(crate.Id) || !ValidId(crate.StopId) || !ids.Add(crate.Id))
                        return (fit, Outcome.InvalidData, null);
                    if (crate.StopId == stopId) last = i;
                }

                // The union of all access paths in a row is exactly this prefix.
                for (int i = 0; i <= last; i++)
                {
                    var crate = crates[i];
                    extractions.Add(crate);
                    (crate.StopId == stopId ? delivery : temporary).Add(crate.Id);
                }
            }

            long count = (long)temporary.Count + delivery.Count;
            if (count > (long.MaxValue - startMinute) / minutesPerCrate)
                return (fit, Outcome.InvalidData, null);

            long finish = startMinute + count * minutesPerCrate;
            if (delivery.Count == 0 || temporary.Count > temporarySlots || finish > endMinute)
                return (fit, Outcome.Infeasible, null);

            return (fit, Outcome.Ready, new Plan(temporary, delivery, extractions, finish));
        }
    }
}
