using System;
using System.Collections.Generic;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public sealed class B921Tests
    {
        // WORKING_VALUE: one in-memory company, amounts in PLN, zero-based days.
        static CashEvent Entry(int id, TimeSpan time, decimal pln) =>
            new CashEvent(new Guid(id, 0, 0, new byte[8]), time, pln);

        [TestCase(4, 1, 0, 0)]
        [TestCase(5, 2, 3, 4)]
        public void ReverseJournalCountsPaidDaysOnlyAfterMidnight(
            int cutoff, int length, int first, int last)
        {
            var midnight = TimeSpan.FromDays(4);
            var a = Entry(1, TimeSpan.FromTicks(1), 10m);
            var b = Entry(2, TimeSpan.FromTicks(2), 20m);
            var purchase = Entry(3, TimeSpan.FromDays(1), -5m);
            var c = Entry(4, midnight - TimeSpan.FromTicks(1), 30m);
            var d = Entry(5, midnight, 40m);
            var journal = new[] { d, c, purchase, b, a };
            var payouts = new HashSet<Guid> { a.Id, b.Id, c.Id, d.Id };
            var days = CompanyDaySeries.Project(0, 0m, journal, TimeSpan.FromDays(cutoff));

            Assert.AreEqual(cutoff, days.Count);
            CollectionAssert.AreEquivalent(new[] { a.Id, b.Id }, days[0].EventIds);
            CollectionAssert.AreEqual(new[] { purchase.Id }, days[1].EventIds);
            Assert.IsEmpty(days[2].EventIds);
            CollectionAssert.AreEqual(new[] { c.Id }, days[3].EventIds);
            if (cutoff == 5) CollectionAssert.AreEqual(new[] { d.Id }, days[4].EventIds);

            var result = Longest(days, payouts);
            TestContext.WriteLine($"WORKING_VALUE midnight={cutoff} (length, first, last)={result}");
            Assert.AreEqual((length, first, last), result);
        }

        [TestCase(0)]
        [TestCase(5)]
        public void EmptyProfileHasNoBounds(int cutoff)
        {
            var days = CompanyDaySeries.Project(0, 0m, Array.Empty<CashEvent>(), TimeSpan.FromDays(cutoff));
            Assert.AreEqual(cutoff, days.Count);
            Assert.IsNull(Longest(days, new HashSet<Guid>()));
        }

        // Use receipt identity, since a day's net balance also includes purchases.
        static (int length, int first, int last)? Longest(
            IEnumerable<CompanyDaySeries.Day> days, HashSet<Guid> payouts)
        {
            (int length, int first, int last)? best = null;
            int length = 0;
            foreach (var day in days)
            {
                length = day.EventIds.Any(payouts.Contains) ? length + 1 : 0;
                if (length > (best?.length ?? 0))
                    best = (length, day.SimulationDay - length + 1, day.SimulationDay);
            }
            return best;
        }
    }
}
