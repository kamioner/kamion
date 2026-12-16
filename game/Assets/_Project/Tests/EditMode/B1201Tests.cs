using System;
using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public sealed class B1201Tests
    {
        // WORKING_VALUE: simulation days and amounts for one company.
        private static OperatingStreak? Find(int midnight, bool omitThird, params int[] active)
        {
            var events = active.Select(d => new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(d), 0m));
            var days = CompanyDaySeries.Project(1, 0m, events, TimeSpan.FromDays(midnight));
            return OperatingStreak.FindLongest(days.Where(d => !omitThird || d.SimulationDay != 3));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EmptyOrMissingDayBreaksTieInFavorOfLaterRun(bool omitThird)
        {
            AssertRange(Find(6, omitThird, 1, 2, 4, 5), 4, 5, 2);
        }

        [TestCase(4)]
        [TestCase(1)]
        public void NoEventsMeansNoStreak(int midnight)
        {
            Assert.That(Find(midnight, false), Is.Null);
        }

        [Test]
        public void LongerEarlierRunWinsAndMultipleEventsCountOnce()
        {
            AssertRange(Find(6, false, 1, 1, 2, 3, 5), 1, 3, 3);
        }

        [Test]
        public void UnfinishedDayDoesNotExtendSingleActiveDay()
        {
            AssertRange(Find(3, false, 2, 2, 3), 2, 2, 1);
        }

        private static void AssertRange(OperatingStreak? result, int start, int end, int length)
        {
            Assert.That(result.HasValue, Is.True);
            Assert.That(result.Value.StartDay, Is.EqualTo(start));
            Assert.That(result.Value.EndDay, Is.EqualTo(end));
            Assert.That(result.Value.Length, Is.EqualTo(length));
        }
    }
}
