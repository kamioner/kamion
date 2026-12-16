using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B1303Tests
    {
        // WORKING_VALUE, amounts in grosze for NUnit attribute arguments.
        [TestCase(2, new int[] {0, 1, 2}, 1, -300)]
        [TestCase(2, new int[] {0, 2}, -1, 0)]
        [TestCase(2, new int[] {}, -1, 0)]
        [TestCase(2, new int[] {3, 4, 6, 7}, 3, 303)]
        [TestCase(1, new int[] {0, 1, 2}, 2, -100)]
        [TestCase(3, new int[] {0, 1}, -1, 0)]
        [TestCase(2, new int[] {0, 1, 3, 4}, 3, 303)]
        public void FindsCompleteWindowWithoutMutation(int length, int[] indices, int first, int grosze)
        {
            decimal[] changes = {-5m, -2m, -1m, 1.01m, 2.02m, 100m, 3m, 0.03m};
            var events = changes.Select((x, i) => new CashReconciliation.CashEvent(
                Guid.NewGuid(), TimeSpan.FromDays(i), x));
            var series = CompanyDaySeries.Project(0, 100m, events, TimeSpan.FromDays(changes.Length));
            var days = indices.Select(i => series[i]).ToArray();
            var before = days.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())).ToArray();

            var peak = RollingEarningsPeak.Find(days, length);

            Assert.That(days.Select(d => (d, d.OpeningPln, d.CalculatedClosingPln, d.EventIds.Single())).ToArray(),
                Is.EqualTo(before));
            Assert.That(peak.HasValue, Is.EqualTo(first >= 0));
            if (first >= 0)
                Assert.That(peak.Value, Is.EqualTo((first, first + length - 1, grosze / 100m)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void RejectsNonPositiveLength(int length)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                RollingEarningsPeak.Find(Array.Empty<CompanyDaySeries.Day>(), length));
        }
    }
}
