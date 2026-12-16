using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public class B1015Tests
    {
        // WORKING_VALUE: journal IDs, simulation days and amounts in PLN.
        private static Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);
        private static CashEvent Entry(int day, int i) =>
            new CashEvent(Id(i), TimeSpan.FromDays(day), i == 2 ? -1m : 1m);

        private static IReadOnlyList<CompanyDaySeries.Day> History(int midnight) =>
            CompanyDaySeries.Project(0, 0m, new[]
            {
                Entry(1, 1), Entry(2, 2), Entry(4, 4), Entry(4, 3), Entry(5, 5), Entry(7, 6)
            }, TimeSpan.FromDays(midnight));

        private static HashSet<Guid> Paid() =>
            new HashSet<Guid> { Id(1), Id(3), Id(4), Id(5), Id(6) };

        [TestCase(0, 0)]
        [TestCase(4, 0)]
        [TestCase(5, 1)]
        [TestCase(6, 1)]
        [TestCase(9, 2)]
        public void FirstPaidEntryAfterEachGapAppearsOnlyOnceDayCloses(int midnight, int count)
        {
            var results = DeliveryAfterGap.Find(History(midnight), Paid());
            Assert.That(results.Count, Is.EqualTo(count));
            if (count > 0)
            {
                Assert.That(results[0].DeliveryId, Is.EqualTo(Id(4)));
                Assert.That(results[0].GapDays, Is.EqualTo(2));
            }
            if (count > 1)
            {
                Assert.That(results[1].DeliveryId, Is.EqualTo(Id(6)));
                Assert.That(results[1].GapDays, Is.EqualTo(1));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(3)]
        public void RejectsReversedRepeatedOrMissingDay(int next)
        {
            var days = History(5);
            Assert.Throws<ArgumentException>(() =>
                DeliveryAfterGap.Find(new[] { days[1], days[next] }, Paid()));
        }
    }
}
