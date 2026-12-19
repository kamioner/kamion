using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class RegattaOarRack
    {
        public readonly struct Item
        {
            public readonly string Id;
            public readonly int LengthMm;

            public Item(string id, int lengthMm)
            {
                Id = id;
                LengthMm = lengthMm;
            }
        }

        public sealed class Plan
        {
            public IReadOnlyList<(string OarId, string SlotId)> Assignments { get; }
            public IReadOnlyList<string> Unassigned { get; }
            public bool Complete => Unassigned.Count == 0;

            internal Plan(List<(string, string)> assignments, List<string> unassigned)
            {
                Assignments = assignments.AsReadOnly();
                Unassigned = unassigned.AsReadOnly();
            }
        }

        // Supply only free slots. Invalid manifests throw before any allocation is returned.
        public static (CargoFit.Verdict Status, Plan Result) Assign(
            CargoFit.Feature? declared, IReadOnlyList<Item> oars, IReadOnlyList<Item> freeSlots)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible)
                return (status, null);

            var ordered = SortedCopy(oars, nameof(oars), false);
            var slots = SortedCopy(freeSlots, nameof(freeSlots), true);
            var eligible = new Stack<string>();
            var assignments = new List<(string, string)>();
            var unassigned = new List<string>();
            int next = 0;
            foreach (var oar in ordered)
            {
                // Shorter oars keep all previous candidates. Push shortest and lowest ID last.
                while (next < slots.Count && slots[next].LengthMm >= oar.LengthMm)
                    eligible.Push(slots[next++].Id);

                if (eligible.Count == 0)
                    unassigned.Add(oar.Id);
                else
                    assignments.Add((oar.Id, eligible.Pop()));
            }
            return (status, new Plan(assignments, unassigned));
        }

        private static List<Item> SortedCopy(IReadOnlyList<Item> items, string parameter, bool reverseIds)
        {
            if (items == null) throw new ArgumentNullException(parameter);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var copy = new List<Item>();
            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id))
                    throw new ArgumentException("Expected unique, non-blank IDs.", parameter);
                if (item.LengthMm <= 0)
                    throw new ArgumentOutOfRangeException(parameter, "Length must be positive.");
                copy.Add(item);
            }
            copy.Sort((a, b) =>
            {
                int length = b.LengthMm.CompareTo(a.LengthMm);
                if (length != 0) return length;
                return reverseIds ? string.CompareOrdinal(b.Id, a.Id) : string.CompareOrdinal(a.Id, b.Id);
            });
            return copy;
        }
    }
}
