using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class CrateSlotDemand
    {
        public readonly struct Group
        {
            public readonly string OwnerId, TypeId;
            public readonly long Units, Slots, FreeUnits;

            internal Group(string ownerId, string typeId, long units, long capacity)
            {
                OwnerId = ownerId;
                TypeId = typeId;
                Units = units;
                long remainder = units % capacity;
                Slots = units / capacity + (remainder == 0 ? 0 : 1);
                FreeUnits = remainder == 0 ? 0 : capacity - remainder;
            }
        }

        // Brak wartości liczbowych oznacza, że CargoFit nie dopuścił obliczeń.
        public static (CargoFit.Verdict Status, IReadOnlyList<Group> Groups,
            long? RequiredSlots, long? FreeUnits, long? MissingSlots) Calculate(
            CargoFit.Feature? declared, long availableSlots,
            IEnumerable<(string OwnerId, string TypeId, long Units)> batches,
            IReadOnlyDictionary<string, long> capacities)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, Array.Empty<Group>(), null, null, null);

            if (availableSlots < 0) throw new ArgumentOutOfRangeException(nameof(availableSlots));
            if (batches == null) throw new ArgumentNullException(nameof(batches));
            if (capacities == null) throw new ArgumentNullException(nameof(capacities));

            // Słownik wywołującego może ignorować wielkość liter.
            var limits = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var pair in capacities)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value <= 0)
                    throw new ArgumentException("Nieprawidłowy typ lub pojemność.", nameof(capacities));
                limits.Add(pair.Key, pair.Value);
            }

            var owners = new SortedDictionary<string, SortedDictionary<string, long>>(StringComparer.Ordinal);
            foreach (var (owner, type, units) in batches)
            {
                if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(type) || units <= 0)
                    throw new ArgumentException("Nieprawidłowa partia skrzynek.", nameof(batches));
                if (!limits.ContainsKey(type))
                    throw new ArgumentException($"Brak pojemności typu {type}.", nameof(capacities));
                if (!owners.TryGetValue(owner, out var types))
                    owners.Add(owner, types = new SortedDictionary<string, long>(StringComparer.Ordinal));
                types.TryGetValue(type, out long previous);
                types[type] = checked(previous + units);
            }

            var groups = new List<Group>();
            long required = 0, free = 0;
            foreach (var owner in owners)
            foreach (var type in owner.Value)
            {
                var group = new Group(owner.Key, type.Key, type.Value, limits[type.Key]);
                groups.Add(group);
                required = checked(required + group.Slots);
                free = checked(free + group.FreeUnits);
            }
            return (fit.Status, groups.AsReadOnly(), required, free, Math.Max(0L, required - availableSlots));
        }
    }
}
