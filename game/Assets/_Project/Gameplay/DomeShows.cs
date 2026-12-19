using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public static class DomeShows
    {
        public readonly struct Show
        {
            public readonly string Id;
            public readonly long StartMinute;
            public readonly long EndMinute;

            public Show(string id, long startMinute, long endMinute)
            {
                Id = id;
                StartMinute = startMinute;
                EndMinute = endMinute;
            }
        }

        // Null means cargo blocked planning. An empty schedule means no show fits.
        public static (CargoFit.Verdict Status, IReadOnlyList<Show> Selected) Plan(
            CargoFit.Feature? declared, long readyMinute, long teardownMinute,
            long breakMinutes, IEnumerable<Show> shows)
        {
            var status = CargoFit.Check(CargoFit.Feature.Pallets, declared).Status;
            if (status != CargoFit.Verdict.Compatible) return (status, null);

            if (readyMinute < 0) throw new ArgumentOutOfRangeException(nameof(readyMinute));
            if (teardownMinute < readyMinute) throw new ArgumentOutOfRangeException(nameof(teardownMinute));
            if (breakMinutes < 0) throw new ArgumentOutOfRangeException(nameof(breakMinutes));
            if (shows == null) throw new ArgumentNullException(nameof(shows));

            var ids = new HashSet<string>(StringComparer.Ordinal);
            var candidates = new List<Show>();
            foreach (var show in shows)
            {
                if (string.IsNullOrWhiteSpace(show.Id) || !ids.Add(show.Id))
                    throw new ArgumentException("Expected unique, nonblank show IDs.", nameof(shows));
                if (show.StartMinute < 0 || show.EndMinute <= show.StartMinute)
                    throw new ArgumentException("Expected a positive interval in simulation minutes.", nameof(shows));

                // Subtraction is safe even when the break would extend beyond long.MaxValue.
                if (show.StartMinute >= readyMinute && show.EndMinute <= teardownMinute - breakMinutes)
                    candidates.Add(show);
            }

            candidates.Sort((a, b) =>
            {
                int end = a.EndMinute.CompareTo(b.EndMinute);
                return end != 0 ? end : string.CompareOrdinal(a.Id, b.Id);
            });

            // With a uniform break, the earliest finish leaves the most time for later shows.
            var selected = new List<Show>();
            long available = readyMinute;
            foreach (var show in candidates)
            {
                if (show.StartMinute < available) continue;
                selected.Add(show);
                available = checked(show.EndMinute + breakMinutes);
            }
            return (status, selected.AsReadOnly());
        }
    }
}
