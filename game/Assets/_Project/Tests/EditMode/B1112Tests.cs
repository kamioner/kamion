using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public sealed class B1112Tests
    {
        // WORKING_VALUE
        [TestCase(false)]
        [TestCase(true)]
        public void MinimumIncludesIdleDayInAscendingOrder(bool reverse)
        {
            var journal = new[]
            {
                new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(5), -12.25m),
                new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(7), 5m)
            };
            var days = CompanyDaySeries.Project(4, 10m, journal, TimeSpan.FromDays(8));
            Assert.That(days[2].EventIds, Is.Empty);

            var result = DayBalanceExtremes.FindMinimum(reverse ? days.Reverse() : days);

            Assert.That(result.MinimumClosingPln, Is.EqualTo(-2.25m));
            Assert.That(result.SimulationDays, Is.EqualTo(new[] { 5, 6 }));
        }

        [Test]
        public void NoCompletedDayHasNoMinimum()
        {
            var days = CompanyDaySeries.Project(4, 10m, Array.Empty<CashEvent>(), TimeSpan.FromDays(4));
            var result = DayBalanceExtremes.FindMinimum(days);

            Assert.That(result.MinimumClosingPln, Is.Null);
            Assert.That(result.SimulationDays, Is.Empty);
        }
    }
}
