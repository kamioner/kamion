using System;
using System.Collections.Generic;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1203Tests
    {
        // WORKING_VALUE
        static IReadOnlyList<CompanyDaySeries.Day> Days() =>
            CompanyDaySeries.Project(1, 0m, Array.Empty<CashReconciliation.CashEvent>(), TimeSpan.FromDays(5));

        [Test]
        public void ObservedZeroSplitsRangesWithoutChangingDays()
        {
            var days = Days();
            var observed = new Dictionary<int, decimal> { [3] = 0m };
            Assert.That(ClosingCoverage.MissingRanges(days, observed), Is.EqualTo(new[] { (1, 2), (4, 4) }));
            Assert.That(ClosingCoverage.MissingRanges(days), Is.EqualTo(new[] { (1, 4) }));
        }

        [Test]
        public void OmittedDaysBreakRanges()
        {
            var days = Days();
            var subset = new[] { days[1], days[3] };
            Assert.That(ClosingCoverage.MissingRanges(subset), Is.EqualTo(new[] { (2, 2), (4, 4) }));
        }

        [Test]
        public void EmptyAndFullyObservedInputsHaveNoRanges()
        {
            Assert.That(ClosingCoverage.MissingRanges(Array.Empty<CompanyDaySeries.Day>()), Is.Empty);
            var observed = new Dictionary<int, decimal> { [1] = -1m, [2] = 0m, [3] = 1m, [4] = 2m };
            Assert.That(ClosingCoverage.MissingRanges(Days(), observed), Is.Empty);
        }

        [Test]
        public void RejectsReversedDays()
        {
            var days = Days();
            Assert.Throws<ArgumentException>(() => ClosingCoverage.MissingRanges(new[] { days[1], days[0] }));
        }
    }
}
