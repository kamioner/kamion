using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class PetanqueRakePeak
    {
        public enum Outcome { BlockedByCargo, InvalidData, Ready }

        public readonly struct Requirement
        {
            public readonly string ClassId;
            public readonly long Peak;
            public readonly long ToDeliver;

            internal Requirement(string classId, long peak, long stock)
            {
                ClassId = classId;
                Peak = peak;
                ToDeliver = Math.Max(0L, peak - stock);
            }
        }

        // Each loan occupies [FromMinute, ToMinute). Stock is local, delivery is uncapped.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<Requirement> Results)
            Calculate(CargoFit.Feature? declared,
                IReadOnlyList<(string ClassId, long Stock)> inventory,
                IReadOnlyList<(string Id, string ClassId, long FromMinute, long ToMinute, long Count)> loans)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.BlockedByCargo, null);
            if (inventory == null || loans == null)
                return (fit, Outcome.InvalidData, null);

            var classes = new SortedDictionary<string, WidthClass>(StringComparer.Ordinal);
            foreach (var item in inventory)
            {
                if (string.IsNullOrWhiteSpace(item.ClassId) || item.Stock < 0 ||
                    classes.ContainsKey(item.ClassId))
                    return (fit, Outcome.InvalidData, null);
                classes.Add(item.ClassId, new WidthClass(item.Stock));
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var loan in loans)
            {
                if (string.IsNullOrWhiteSpace(loan.Id) || !ids.Add(loan.Id) ||
                    string.IsNullOrWhiteSpace(loan.ClassId) ||
                    !classes.TryGetValue(loan.ClassId, out var width) ||
                    loan.FromMinute < 0 || loan.ToMinute <= loan.FromMinute || loan.Count <= 0)
                    return (fit, Outcome.InvalidData, null);

                width.Events.Add((loan.FromMinute, loan.Id, loan.Count));
                width.Events.Add((loan.ToMinute, loan.Id, -loan.Count));
            }

            var results = new List<Requirement>(classes.Count);
            foreach (var pair in classes)
            {
                var events = pair.Value.Events;
                events.Sort((a, b) =>
                {
                    int time = a.Minute.CompareTo(b.Minute);
                    if (time != 0) return time;
                    int issue = (a.Delta > 0).CompareTo(b.Delta > 0);
                    return issue != 0 ? issue : string.CompareOrdinal(a.Id, b.Id);
                });

                long active = 0, peak = 0;
                foreach (var change in events)
                {
                    if (change.Delta > long.MaxValue - active)
                        return (fit, Outcome.InvalidData, null);
                    active += change.Delta;
                    peak = Math.Max(peak, active);
                }
                results.Add(new Requirement(pair.Key, peak, pair.Value.Stock));
            }
            return (fit, Outcome.Ready, results.AsReadOnly());
        }

        private sealed class WidthClass
        {
            internal readonly long Stock;
            internal readonly List<(long Minute, string Id, long Delta)> Events =
                new List<(long, string, long)>();

            internal WidthClass(long stock) => Stock = stock;
        }
    }
}
