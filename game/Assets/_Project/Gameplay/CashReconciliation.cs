using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    /// <summary>Read-only audit of one company's copied cash journal, in PLN.</summary>
    public static class CashReconciliation
    {
        public readonly struct CashEvent
        {
            public readonly Guid Id;
            public readonly TimeSpan SimulationTime;
            public readonly decimal SignedPln;

            public CashEvent(Guid id, TimeSpan simulationTime, decimal signedPln)
            {
                if (id == Guid.Empty) throw new ArgumentException("Missing cash event ID.", nameof(id));
                Id = id;
                SimulationTime = simulationTime;
                SignedPln = signedPln;
            }
        }

        public sealed class Day
        {
            public int SimulationDay { get; }
            public decimal OpeningPln { get; }
            // Expected = observed opening + signed events with distinct IDs.
            public decimal ExpectedClosingPln { get; }
            public decimal ObservedClosingPln { get; }
            public decimal DifferencePln => ObservedClosingPln - ExpectedClosingPln;
            public IReadOnlyList<Guid> EventIds { get; }
            public IReadOnlyList<Guid> DuplicateIds { get; }

            internal Day(int day, decimal opening, decimal closing, List<CashEvent> events, HashSet<Guid> seen)
            {
                SimulationDay = day;
                OpeningPln = opening;
                ObservedClosingPln = closing;
                var ids = new List<Guid>();
                var duplicates = new List<Guid>();
                decimal expected = opening;
                foreach (var item in events)
                {
                    if (!seen.Add(item.Id))
                    {
                        duplicates.Add(item.Id);
                        continue;
                    }
                    ids.Add(item.Id);
                    expected += item.SignedPln;
                }
                ExpectedClosingPln = expected;
                EventIds = ids.AsReadOnly();
                DuplicateIds = duplicates.AsReadOnly();
            }
        }

        /// <summary>
        /// Start with a confirmed opening on the first supplied day. Return one total
        /// per day until the first break in day order or observed balance continuity.
        /// </summary>
        public static IEnumerable<decimal> CumulativeDifferencesPln(IEnumerable<Day> days)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));

            Day previous = null;
            decimal total = 0m;
            foreach (var day in days)
            {
                if (day == null || (previous != null &&
                    (day.SimulationDay != (long)previous.SimulationDay + 1 ||
                     day.OpeningPln != previous.ObservedClosingPln)))
                    yield break;

                total += day.DifferencePln;
                yield return total;
                previous = day;
            }
        }

        // Simulation time is elapsed since day 0 midnight. Each observed close opens
        // the next day, so a missing entry does not propagate to later reports.
        public static IReadOnlyList<Day> Audit(int firstDay, decimal openingPln,
            IReadOnlyList<decimal> observedClosingsPln, IEnumerable<CashEvent> events)
        {
            if (firstDay < 0) throw new ArgumentOutOfRangeException(nameof(firstDay));
            if (observedClosingsPln == null) throw new ArgumentNullException(nameof(observedClosingsPln));
            if (events == null) throw new ArgumentNullException(nameof(events));

            var journal = new List<CashEvent>[observedClosingsPln.Count];
            for (int i = 0; i < journal.Length; i++) journal[i] = new List<CashEvent>();
            foreach (var item in events)
            {
                if (item.Id == Guid.Empty) throw new ArgumentException("Missing cash event ID.", nameof(events));
                int index = item.SimulationTime.Days - firstDay;
                if (item.SimulationTime < TimeSpan.Zero || index < 0 || index >= journal.Length)
                    throw new ArgumentOutOfRangeException(nameof(events), "Event outside the audit period.");
                journal[index].Add(item);
            }

            // Earliest day wins across days, journal order breaks ties within a day.
            var seen = new HashSet<Guid>();
            var days = new List<Day>(journal.Length);
            for (int i = 0; i < journal.Length; i++)
            {
                decimal closing = observedClosingsPln[i];
                days.Add(new Day(checked(firstDay + i), openingPln, closing, journal[i], seen));
                openingPln = closing;
            }
            return days.AsReadOnly();
        }
    }
}
