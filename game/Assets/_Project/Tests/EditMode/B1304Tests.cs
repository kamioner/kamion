using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;
using Day = Game.Gameplay.CompanyDaySeries.Day;
using Stop = Game.Gameplay.CompanyLossRun.StopReason;

namespace Game.Tests.EditMode
{
    public sealed class B1304Tests
    {
        private static Day D(int day, decimal change) => CompanyDaySeries.Project(day, 100m,
            new[] { new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(day), change) },
            TimeSpan.FromDays(day + 1))[0];

        private static void Check(int start, int count, decimal loss, Stop reason, params Day[] days)
        {
            var before = (Day[])days.Clone();
            var result = CompanyLossRun.Calculate(days, start);
            Assert.That(days, Is.EqualTo(before));
            Assert.That(result.DayCount, Is.EqualTo(count));
            Assert.That(result.LossPln, Is.EqualTo(loss));
            Assert.That(result.Reason, Is.EqualTo(reason));
        }

        [Test]
        public void ZeroSeparatesRuns() =>
            Check(3, 2, 6m, Stop.Zero, D(0, -8), D(1, 0), D(2, -4), D(3, -2));

        [Test]
        public void StopsAtProfitAndIgnoresLaterDays() =>
            Check(2, 1, 0.01m, Stop.Profit, D(3, -8), D(2, -0.01m), D(1, 2));

        [Test]
        public void DoesNotCrossGap() =>
            Check(3, 1, 2m, Stop.Gap, D(1, -8), D(3, -2));

        [Test]
        public void MissingRequestedDayIsDistinctFromGap() =>
            Check(2, 0, 0m, Stop.MissingDay, D(1, -8), D(3, -2));

        [Test]
        public void EmptyHistory() => Check(0, 0, 0m, Stop.MissingDay);

        [Test]
        public void FirstDuplicateWinsAndHistoryEnds() =>
            Check(1, 2, 0.3m, Stop.StartOfHistory, D(1, -0.1m), D(0, -0.2m), D(1, 1));

        [Test]
        public void ZeroToday() => Check(1, 0, 0m, Stop.Zero, D(0, -8), D(1, 0));

        [Test]
        public void ProfitToday() => Check(1, 0, 0m, Stop.Profit, D(0, -8), D(1, 1));
    }
}
