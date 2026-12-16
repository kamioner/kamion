using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public class B1009Tests
    {
        // WORKING_VALUE: simulation days, hours and amounts in PLN.
        private static CashEvent Entry(int day, int hour, decimal amount) =>
            new CashEvent(Guid.NewGuid(), new TimeSpan(day, hour, 0, 0), amount);

        [Test]
        public void MiddlePeriodIncludesEmptyDayAndOnlyPurchasesInsideWindow()
        {
            var days = CompanyDaySeries.Project(4, 100m, new[]
            {
                Entry(4, 1, 50m), Entry(5, 2, 80m), Entry(7, 0, -30m), Entry(8, 0, -12m)
            }, TimeSpan.FromDays(9));

            Assert.That(CompanyPeriodResult.TryCalculate(days, 5, 7, out var period), Is.True);
            Assert.That(period.OpeningPln, Is.EqualTo(150m));
            Assert.That(period.CalculatedClosingPln, Is.EqualTo(200m));
            Assert.That(period.CalculatedResultPln, Is.EqualTo(80m - 30m));
            Assert.That(period.ObservedClosingPln, Is.Null);
            Assert.That(CompanyPeriodResult.TryCalculate(days, 6, 6, out var empty), Is.True);
            Assert.That(empty.CalculatedResultPln, Is.Zero);
        }

        [TestCase(5, 9)]
        [TestCase(3, 5)]
        [TestCase(7, 6)]
        public void IncompleteOrReversedWindowHasNoResult(int first, int last)
        {
            var days = CompanyDaySeries.Project(4, 100m, Array.Empty<CashEvent>(), TimeSpan.FromDays(9));
            Assert.That(CompanyPeriodResult.TryCalculate(days, first, last, out var result), Is.False);
            Assert.That(result, Is.Null);
        }
    }
}
