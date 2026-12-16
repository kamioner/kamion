using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public class B1301Tests
    {
        [Test]
        public void FirstMaximumWins() =>
            Check(1, 60m, new[] { 0m, -30m, 0m }, 50m, 20m, 2);

        [Test]
        public void OpeningBelowReserveButClosingAtReserveHasNoShortfall() =>
            Check(1, 0m, new[] { 50m }, 50m, 0m, null);

        [Test]
        public void EmptySeriesHasNoShortfall() =>
            Check(1, 0m, Array.Empty<decimal>(), 50m, 0m, null);

        [Test]
        public void EqualNegativeClosingsKeepInputOrderAndGrosze() =>
            Check(7, 0m, new[] { -0.01m, 0m }, 50.02m, 50.03m, 8, true);

        [Test]
        public void SimulationDayZeroIsValid() =>
            Check(0, 40m, new[] { 0m }, 50m, 10m, 0);

        static void Check(int start, decimal opening, decimal[] changes, decimal reserve,
            decimal expected, int? day, bool reverse = false)
        {
            var events = changes.Select((amount, i) =>
                new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(start + i), amount));
            var days = CompanyDaySeries.Project(start, opening, events,
                TimeSpan.FromDays(start + changes.Length)).ToArray();
            if (reverse) Array.Reverse(days);
            var before = days.ToArray();
            var ids = days.SelectMany(d => d.EventIds).ToArray();

            var result = ShiftReserveFloor.Calculate(days, reserve);

            Assert.That(result.MaxShortfallPln, Is.EqualTo(expected));
            Assert.That(result.FirstSimulationDay, Is.EqualTo(day));
            Assert.That(days, Is.EqualTo(before));
            Assert.That(days.SelectMany(d => d.EventIds).ToArray(), Is.EqualTo(ids));
        }
    }
}
