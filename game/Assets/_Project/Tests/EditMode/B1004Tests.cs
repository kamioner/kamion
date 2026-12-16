using System;
using NUnit.Framework;
using static Game.Gameplay.CashReconciliation;

namespace Game.Tests.EditMode
{
    public sealed class B1004Tests
    {
        // WORKING_VALUE: simulation days and PLN amounts for one company.
        [Test]
        public void IdleDayKeepsShortageUntilRecovery()
        {
            var days = Audit(4, 100m, new[] { 90m, 90m, 100m }, Array.Empty<CashEvent>());
            Assert.That(days[1].OpeningPln, Is.EqualTo(90m));
            Assert.That(days[1].DifferencePln, Is.Zero);
            Assert.That(CumulativeDifferencesPln(days), Is.EqualTo(new[] { -10m, -10m, 0m }));
            Assert.That(CumulativeDifferencesPln(new[] { days[0], days[2] }), Is.EqualTo(new[] { -10m }));
        }

        [Test]
        public void AddsOnlyNewShortagesAndStopsAtUnrelatedOpening()
        {
            var payment = new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(4), 20m);
            var days = Audit(4, 100m, new[] { 110m, 105m, 120m }, new[] { payment });
            Assert.That(CumulativeDifferencesPln(days), Is.EqualTo(new[] { -10m, -15m, 0m }));
            var unrelated = Audit(5, 100m, new[] { 100m }, Array.Empty<CashEvent>());
            Assert.That(CumulativeDifferencesPln(new[] { days[0], unrelated[0] }), Is.EqualTo(new[] { -10m }));
            Assert.That(CumulativeDifferencesPln(Array.Empty<Day>()), Is.Empty);
        }
    }
}
