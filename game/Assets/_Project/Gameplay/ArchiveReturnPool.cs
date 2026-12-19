using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class ArchiveReturnPool
    {
        public readonly struct Crate
        {
            public readonly string Id;
            public readonly bool Empty, Damaged;
            public readonly long ReadyMinute, DueMinute;

            public Crate(string id, bool empty, bool damaged, long readyMinute, long dueMinute)
            {
                Id = id;
                Empty = empty;
                Damaged = damaged;
                ReadyMinute = readyMinute;
                DueMinute = dueMinute;
            }
        }

        public enum Reason { Damaged, NotEmpty, NotReady, NoSpace }

        public sealed class Plan
        {
            public IReadOnlyList<string> Taken { get; }
            public IReadOnlyList<(string Id, Reason Why)> Left { get; }

            internal Plan(List<string> taken, List<(string Id, Reason Why)> left)
            {
                Taken = taken.AsReadOnly();
                Left = left.AsReadOnly();
            }
        }

        // Times are absolute simulation minutes. Overdue crates keep their original priority.
        public static (CargoFit.Verdict Status, Plan Result) Select(
            CargoFit.Feature? declared, long departureMinute, int slots, IReadOnlyList<Crate> crates)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared);
            if (fit.Status != CargoFit.Verdict.Compatible)
                return (fit.Status, null);

            if (departureMinute < 0) throw new ArgumentOutOfRangeException(nameof(departureMinute));
            if (slots < 0) throw new ArgumentOutOfRangeException(nameof(slots));
            if (crates == null) throw new ArgumentNullException(nameof(crates));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Crate>();
            var left = new List<(string Id, Reason Why)>();
            foreach (var crate in crates)
            {
                if (string.IsNullOrWhiteSpace(crate.Id) || crate.Id.Trim() != crate.Id || !ids.Add(crate.Id))
                    throw new ArgumentException("Expected unique, nonblank, trimmed crate IDs.", nameof(crates));
                if (crate.ReadyMinute < 0 || crate.DueMinute < 0)
                    throw new ArgumentOutOfRangeException(nameof(crates), "Negative simulation minute.");

                if (crate.Damaged) left.Add((crate.Id, Reason.Damaged));
                else if (!crate.Empty) left.Add((crate.Id, Reason.NotEmpty));
                else if (crate.ReadyMinute > departureMinute) left.Add((crate.Id, Reason.NotReady));
                else candidates.Add(crate);
            }

            candidates.Sort((a, b) =>
            {
                int order = a.DueMinute.CompareTo(b.DueMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            var taken = new List<string>();
            foreach (var crate in candidates)
            {
                if (taken.Count < slots) taken.Add(crate.Id);
                else left.Add((crate.Id, Reason.NoSpace));
            }
            left.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            return (fit.Status, new Plan(taken, left));
        }
    }
}
