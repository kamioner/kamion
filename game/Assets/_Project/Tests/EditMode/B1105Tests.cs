using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public class B1105Tests
    {
        // WORKING_VALUE: simulation days, IDs and PLN.
        private static Guid Id(int i) => new Guid(i, 0, 0, new byte[8]);

        private static IReadOnlyList<DeliveryAfterGap> Report()
        {
            var events = new[]
            {
                new CashEvent(Id(4), TimeSpan.Zero, 1m),
                new CashEvent(Id(3), TimeSpan.FromDays(4), 1m),
                new CashEvent(Id(2), TimeSpan.FromDays(6), 1m),
                new CashEvent(Id(1), TimeSpan.FromDays(10), 1m)
            };
            var days = CompanyDaySeries.Project(0, 0m, events, TimeSpan.FromDays(11));
            return DeliveryAfterGap.Find(days, new HashSet<Guid> { Id(4), Id(3), Id(2), Id(1) });
        }

        [Test]
        public void KeepsBothThreeDayReturnsInReportOrder()
        {
            var report = Report();
            Assert.That(report.Count, Is.EqualTo(3));
            Assert.That(report[0].GapDays, Is.EqualTo(3));
            Assert.That(report[1].GapDays, Is.EqualTo(1));
            Assert.That(report[2].GapDays, Is.EqualTo(3));
            Assert.That(LongestBreakReturn.Find(report), Is.EqualTo(new[] { report[0], report[2] }));
        }

        [Test]
        public void LaterMaximumExcludesShorterGapAndRepeatedId()
        {
            var report = Report();
            var rows = new[] { report[1], report[2], report[2], report[0] };
            Assert.That(LongestBreakReturn.Find(rows), Is.EqualTo(new[] { report[2], report[0] }));
        }

        [Test]
        public void EmptyHistoryHasNoReturns()
        {
            var report = DeliveryAfterGap.Find(Array.Empty<CompanyDaySeries.Day>(), new HashSet<Guid>());
            Assert.That(LongestBreakReturn.Find(report), Is.Empty);
        }
    }
}
