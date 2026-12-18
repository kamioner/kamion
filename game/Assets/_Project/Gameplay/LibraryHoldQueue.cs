using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class LibraryHoldQueue
    {
        public enum Outcome { NotEvaluated, InvalidData, NoSolution, Success }

        public readonly struct Hold
        {
            public readonly string Id;
            public readonly long RequestedMinute;
            public readonly long ExpiresMinute;
            public readonly bool Cancelled;

            public Hold(string id, long requestedMinute, long expiresMinute, bool cancelled = false)
            {
                Id = id;
                RequestedMinute = requestedMinute;
                ExpiresMinute = expiresMinute;
                Cancelled = cancelled;
            }
        }

        // One title per call. All minutes share the same simulation epoch.
        public static (CargoFit.Verdict Fit, Outcome Status, IReadOnlyList<string> ServedIds,
            IReadOnlyList<string> WaitingIds) Allocate(CargoFit.Feature? declared,
            int available, long issueMinute, IReadOnlyList<Hold> holds)
        {
            var fit = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            var empty = Array.Empty<string>();
            if (fit != CargoFit.Verdict.Compatible)
                return (fit, Outcome.NotEvaluated, empty, empty);
            if (available < 0 || issueMinute < 0 || holds == null)
                return (fit, Outcome.InvalidData, empty, empty);

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var active = new List<Hold>();
            foreach (var hold in holds)
            {
                if (string.IsNullOrWhiteSpace(hold.Id) || !ids.Add(hold.Id) ||
                    hold.RequestedMinute < 0 || hold.ExpiresMinute <= hold.RequestedMinute)
                    return (fit, Outcome.InvalidData, empty, empty);

                if (!hold.Cancelled && hold.RequestedMinute <= issueMinute && issueMinute < hold.ExpiresMinute)
                    active.Add(hold);
            }

            active.Sort((a, b) =>
            {
                int order = a.RequestedMinute.CompareTo(b.RequestedMinute);
                return order != 0 ? order : string.CompareOrdinal(a.Id, b.Id);
            });

            // Bound both array sizes by the queue length even at maximum stock.
            int count = Math.Min(available, active.Count);
            var served = new string[count];
            var waiting = new string[active.Count - count];
            for (int i = 0; i < count; i++) served[i] = active[i].Id;
            for (int i = count; i < active.Count; i++) waiting[i - count] = active[i].Id;
            return (fit, count == 0 ? Outcome.NoSolution : Outcome.Success, served, waiting);
        }
    }
}
