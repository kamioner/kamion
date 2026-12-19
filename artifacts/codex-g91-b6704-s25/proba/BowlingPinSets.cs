using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Gameplay
{
    public static class BowlingPinSets
    {
        public readonly struct Pin
        {
            public readonly string Id;
            public readonly string Model;
            public readonly string WearClass;
            public readonly bool Damaged;

            public Pin(string id, string model, string wearClass, bool damaged)
            {
                Id = id;
                Model = model;
                WearClass = wearClass;
                Damaged = damaged;
            }
        }

        public sealed class Group
        {
            public string Model { get; }
            public string WearClass { get; }
            public IReadOnlyList<IReadOnlyList<string>> Sets { get; }
            public IReadOnlyList<string> Remainder { get; }

            internal Group(string model, string wearClass, List<string> ids, int size)
            {
                Model = model;
                WearClass = wearClass;
                ids.Sort(StringComparer.Ordinal);
                var sets = new List<IReadOnlyList<string>>(ids.Count / size);
                int offset = 0;
                while (ids.Count - offset >= size)
                {
                    sets.Add(ids.GetRange(offset, size).AsReadOnly());
                    offset += size;
                }
                Sets = sets.AsReadOnly();
                Remainder = ids.GetRange(offset, ids.Count - offset).AsReadOnly();
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<Group> Groups { get; }
            public bool CanDeliver => Groups.Any(group => group.Sets.Count > 0);

            internal Plan(List<Group> groups) => Groups = groups.AsReadOnly();
        }

        // Inventory is a snapshot. Only undamaged pins participate in the partition.
        public static (CargoFit.Verdict Status, Plan Result) Prepare(
            IReadOnlyList<Pin> stock, int setSize, CargoFit.Feature? declared)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (stock == null) throw new ArgumentNullException(nameof(stock));
            if (setSize <= 0) throw new ArgumentOutOfRangeException(nameof(setSize));

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var buckets = new Dictionary<(string Model, string WearClass), List<string>>();
            foreach (var pin in stock)
            {
                if (string.IsNullOrWhiteSpace(pin.Id) || string.IsNullOrWhiteSpace(pin.Model)
                    || string.IsNullOrWhiteSpace(pin.WearClass))
                    throw new ArgumentException("Pin ID, model and wear class are required.", nameof(stock));
                if (!seen.Add(pin.Id))
                    throw new ArgumentException("Duplicate pin ID.", nameof(stock));
                if (pin.Damaged) continue;

                var key = (pin.Model, pin.WearClass);
                if (!buckets.TryGetValue(key, out var ids))
                    buckets.Add(key, ids = new List<string>());
                ids.Add(pin.Id);
            }

            var groups = buckets.OrderBy(pair => pair.Key.Model, StringComparer.Ordinal)
                .ThenBy(pair => pair.Key.WearClass, StringComparer.Ordinal)
                .Select(pair => new Group(pair.Key.Model, pair.Key.WearClass, pair.Value, setSize))
                .ToList();
            return (fit.Status, new Plan(groups));
        }
    }
}
