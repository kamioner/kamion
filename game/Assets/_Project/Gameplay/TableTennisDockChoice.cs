using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    // B-9707: earliest free gap in each dock's working hours after subtracting reservations.
    // Half-open intervals [from, to) in continuous simulation minutes; touching a reservation is allowed.
    public static class TableTennisDockChoice
    {
        public enum Outcome { InvalidData, Infeasible, Selected }

        // Working window [OpenMinute, CloseMinute) of one dock.
        public sealed class Dock
        {
            public string Id;
            public long OpenMinute, CloseMinute;
        }

        // Reservation [StartMinute, EndMinute) on a dock; may touch a service window on both sides.
        public readonly struct Reservation
        {
            public readonly string DockId;
            public readonly long StartMinute, EndMinute;

            public Reservation(string dockId, long startMinute, long endMinute)
            {
                DockId = dockId;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        public readonly struct Choice
        {
            public readonly string DockId;
            public readonly long StartMinute, FinishMinute, WaitMinutes;

            internal Choice(string dockId, long startMinute, long finishMinute, long waitMinutes)
            {
                DockId = dockId;
                StartMinute = startMinute;
                FinishMinute = finishMinute;
                WaitMinutes = waitMinutes;
            }
        }

        public static (CargoFit.Verdict Fit, Outcome? Status, Choice? Selection) Choose(
            CargoFit.Feature? declared, long arrivalMinute, long serviceMinutes,
            IReadOnlyList<Dock> docks, IReadOnlyList<Reservation> reservations)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (fit != CargoFit.Verdict.Compatible) return (fit, null, null);

            if (arrivalMinute < 0 || serviceMinutes <= 0 || docks == null || reservations == null)
                return (fit, Outcome.InvalidData, null);

            var schedules = new Dictionary<string, List<KeyValuePair<int, Reservation>>>(StringComparer.Ordinal);
            var windows = new Dictionary<string, Dock>(StringComparer.Ordinal);
            foreach (var dock in docks)
            {
                if (dock == null || !ValidId(dock.Id) || windows.ContainsKey(dock.Id) ||
                    dock.OpenMinute < 0 || dock.CloseMinute <= dock.OpenMinute)
                    return (fit, Outcome.InvalidData, null);
                windows.Add(dock.Id, dock);
                schedules.Add(dock.Id, new List<KeyValuePair<int, Reservation>>());
            }

            for (int i = 0; i < reservations.Count; i++)
            {
                Reservation block = reservations[i];
                if (block.StartMinute < 0 || block.EndMinute <= block.StartMinute ||
                    !ValidId(block.DockId) || !schedules.TryGetValue(block.DockId, out var schedule))
                    return (fit, Outcome.InvalidData, null);
                schedule.Add(new KeyValuePair<int, Reservation>(i, block));
            }

            Choice? best = null;
            foreach (var pair in schedules)
            {
                Dock dock = windows[pair.Key];
                var blocks = pair.Value;
                // Stable by original event order for equal starts; inputs are never modified.
                blocks.Sort((a, b) => a.Value.StartMinute != b.Value.StartMinute
                    ? a.Value.StartMinute.CompareTo(b.Value.StartMinute)
                    : a.Key.CompareTo(b.Key));

                long start = Math.Max(arrivalMinute, dock.OpenMinute);
                foreach (var entry in blocks)
                {
                    Reservation block = entry.Value;
                    if (block.EndMinute <= start) continue;
                    // Gap fits; equality means service ends exactly at the reservation start (touch allowed).
                    if (block.StartMinute - start >= serviceMinutes) break;
                    start = block.EndMinute;
                }

                // Subtraction form: CloseMinute >= 0 and start >= 0, so this never overflows.
                if (dock.CloseMinute - start < serviceMinutes) continue;
                long finish = start + serviceMinutes; // Safe: finish <= CloseMinute <= long.MaxValue.

                if (!best.HasValue || start < best.Value.StartMinute ||
                    (start == best.Value.StartMinute && string.CompareOrdinal(pair.Key, best.Value.DockId) < 0))
                    best = new Choice(pair.Key, start, finish, start - arrivalMinute);
            }

            return (fit, best.HasValue ? Outcome.Selected : Outcome.Infeasible, best);
        }

        static bool ValidId(string id) => !string.IsNullOrWhiteSpace(id) && id == id.Trim();
    }
}
