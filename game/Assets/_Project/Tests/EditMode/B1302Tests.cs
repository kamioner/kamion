using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests
{
    public class B1302Tests
    {
        // WORKING_VALUE: synthetic daily changes in PLN.
        static CompanyDaySeries.Day[] Project(params decimal[] changes)
        {
            var events = changes.Select((amount, i) =>
                new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(i), amount));
            return CompanyDaySeries.Project(0, 100m, events, TimeSpan.FromDays(changes.Length)).ToArray();
        }

        [Test]
        public void IncludesExactTargetAndCalculatesLossAndGroszShortfalls()
        {
            var changes = new[] { 10m, -3m, 10.01m, 9.99m, 10m };
            var results = DayProfitTarget.Evaluate(Project(changes), 10m);

            Assert.That(results.Select(r => r.ProfitPln), Is.EqualTo(changes));
            Assert.That(results.Where(r => r.Met).Select(r => r.SimulationDay), Is.EqualTo(new[] { 0, 2, 4 }));
            Assert.That(results.Select(r => r.ShortfallPln), Is.EqualTo(new[] { 0m, 13m, 0m, 0.01m, 0m }));
        }

        [Test]
        public void EmptyRangeHasNoResults()
        {
            Assert.That(DayProfitTarget.Evaluate(Project(), 10m), Is.Empty);
        }

        [Test]
        public void PreservesTiesAndLeavesInputIntact()
        {
            var days = Project(10m, -3m, 10.01m, 9.99m, 10m);
            var input = new[] { days[4], days[0], days[1] };
            var before = input.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())).ToArray();

            var results = DayProfitTarget.Evaluate(input, 10m);

            Assert.That(results.Select(r => r.SimulationDay), Is.EqualTo(new[] { 4, 0, 1 }));
            Assert.That(input.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())),
                Is.EqualTo(before));
        }
    }
}
