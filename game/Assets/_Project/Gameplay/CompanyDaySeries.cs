using System;
using System.Collections.Generic;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Gameplay
{
    /// <summary>Completed simulation days reconstructed from one company's full journal.</summary>
    public static class CompanyDaySeries
    {
        public sealed class Day
        {
            public int SimulationDay { get; }
            public decimal OpeningPln { get; }
            public IReadOnlyList<Guid> EventIds { get; }
            public decimal CalculatedClosingPln { get; }
            // Only CashReconciliation.Audit receives observed balances.
            public decimal? ObservedClosingPln => null;

            internal Day(int day, decimal opening, List<Guid> ids, decimal closing)
            {
                SimulationDay = day;
                OpeningPln = opening;
                EventIds = ids.AsReadOnly();
                CalculatedClosingPln = closing;
            }
        }

        public static IReadOnlyList<Day> Project(int firstDay, decimal openingPln,
            IEnumerable<CashEvent> events, TimeSpan simulationTime)
        {
            if (firstDay < 0) throw new ArgumentOutOfRangeException(nameof(firstDay));
            if (simulationTime < TimeSpan.Zero || simulationTime.Days < firstDay)
                throw new ArgumentOutOfRangeException(nameof(simulationTime));
            if (events == null) throw new ArgumentNullException(nameof(events));

            int count = simulationTime.Days - firstDay;
            var journal = new List<CashEvent>[count];
            foreach (var item in events)
            {
                if (item.Id == Guid.Empty) throw new ArgumentException("Missing cash event ID.", nameof(events));
                int index = item.SimulationTime.Days - firstDay;
                if (item.SimulationTime < TimeSpan.Zero || index < 0)
                    throw new ArgumentOutOfRangeException(nameof(events), "Event before company opening.");
                if (index >= count) continue; // Current and later days are still outside the report.
                (journal[index] ??= new List<CashEvent>()).Add(item);
            }

            // Match Audit: earliest day wins, then journal order within the day.
            var seen = new HashSet<Guid>();
            var days = new List<Day>(count);
            for (int i = 0; i < count; i++)
            {
                decimal closing = openingPln;
                var ids = new List<Guid>();
                if (journal[i] != null)
                {
                    foreach (var item in journal[i])
                    {
                        if (!seen.Add(item.Id)) continue;
                        ids.Add(item.Id);
                        closing += item.SignedPln;
                    }
                }
                days.Add(new Day(firstDay + i, openingPln, ids, closing));
                openingPln = closing;
            }
            return days.AsReadOnly();
        }
    }
}
