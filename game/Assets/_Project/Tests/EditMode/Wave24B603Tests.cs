using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all times, IDs and amounts are synthetic.
    public class Wave24B603Tests
    {
        static TimeSpan Midnight(int day) => TimeSpan.FromDays(day);

        [Test]
        public void JumpMatchesDailyReadsAndReplay()
        {
            var a = new CashEvent(Guid.NewGuid(), Midnight(3) - TimeSpan.FromTicks(1), 25.50m);
            var b = new CashEvent(Guid.NewGuid(), Midnight(4), -10m);
            var current = new CashEvent(Guid.NewGuid(), Midnight(6), 90m);
            var journal = new[] { current, b, a };
            var jump = CompanyDaySeries.Project(2, 100m, journal, Midnight(6));
            var replay = CompanyDaySeries.Project(2, 100m, journal, Midnight(6));
            var balances = new[] { 100m, 125.50m, 125.50m, 115.50m, 115.50m };
            var ids = new[] { new[] { a.Id }, Array.Empty<Guid>(), new[] { b.Id }, Array.Empty<Guid>() };
            Assert.AreEqual(4, jump.Count);
            Assert.AreEqual(jump.Count, replay.Count);
            for (int i = 0; i < jump.Count; i++)
            {
                var daily = CompanyDaySeries.Project(2, 100m, journal, Midnight(3 + i));
                Assert.AreEqual(i + 1, daily.Count);
                foreach (var row in new[] { jump[i], daily[i], replay[i] })
                {
                    Assert.AreEqual(2 + i, row.SimulationDay);
                    Assert.AreEqual(balances[i], row.OpeningPln);
                    CollectionAssert.AreEqual(ids[i], row.EventIds);
                    Assert.AreEqual(balances[i + 1], row.CalculatedClosingPln);
                    Assert.IsNull(row.ObservedClosingPln);
                }
            }
            CollectionAssert.AreEqual(new[] { current, b, a }, journal);
        }

        [Test]
        public void EmptyJournalClosesOnlyAtMidnight()
        {
            var events = Array.Empty<CashEvent>();
            Assert.IsEmpty(CompanyDaySeries.Project(0, -5m, events, Midnight(1) - TimeSpan.FromTicks(1)));
            var days = CompanyDaySeries.Project(0, -5m, events, Midnight(2) + TimeSpan.FromHours(1));
            Assert.AreEqual(2, days.Count);
            foreach (var day in days)
            {
                Assert.IsEmpty(day.EventIds);
                Assert.AreEqual(-5m, day.CalculatedClosingPln);
            }
        }

        [Test]
        public void EarliestDayWinsEvenWhenJournalIsUnordered()
        {
            var id = Guid.NewGuid();
            var first = new CashEvent(id, Midnight(0), 2m);
            var later = new CashEvent(id, Midnight(1), 7m);
            var days = CompanyDaySeries.Project(0, 0m, new[] { later, first, first }, Midnight(2));
            CollectionAssert.AreEqual(new[] { id }, days[0].EventIds);
            Assert.IsEmpty(days[1].EventIds);
            Assert.AreEqual(2m, days[1].CalculatedClosingPln);
        }

        [Test]
        public void RejectsTimeAndReceiptsBeforeOpening()
        {
            var events = new[] { new CashEvent(Guid.NewGuid(), Midnight(0), 1m) };
            Assert.Throws<ArgumentOutOfRangeException>(() => CompanyDaySeries.Project(1, 0m, events, Midnight(0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => CompanyDaySeries.Project(1, 0m, events, Midnight(2)));
        }
    }
}
