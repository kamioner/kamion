using System;
using Game.Gameplay;
using NUnit.Framework;
using CashEvent = Game.Gameplay.CashReconciliation.CashEvent;

namespace Game.Tests.EditMode
{
    public class B1113Tests
    {
        // WORKING_VALUE simulation days and PLN.
        private readonly Guid profile = Guid.NewGuid();

        private static CompanyPeriodResult Result(int first, int last, decimal opening, decimal amount)
        {
            var entry = new CashEvent(Guid.NewGuid(), TimeSpan.FromDays(first), amount);
            var days = CompanyDaySeries.Project(first, opening, new[] { entry }, TimeSpan.FromDays(last + 1));
            Assert.That(CompanyPeriodResult.TryCalculate(days, first, last, out var result), Is.True);
            return result;
        }

        [TestCase(1, 2, 3, 3, 3, 0)]
        [TestCase(0, 1, 1, -2, 3, 5)]
        [TestCase(1, 4, 5, 3, -2, -5)]
        public void ComparesResultsDespiteDifferentOpenings(int end, int start, int last,
            int previous, int current, int expected)
        {
            var left = Result(0, end, 100m, previous);
            var right = Result(start, last, 200m, current);
            Assert.That(PeriodResultDelta.TryCalculate((profile, 0, end, left),
                (profile, start, last, right), out var delta), Is.True);
            Assert.That(delta, Is.EqualTo((decimal)expected));
        }

        [TestCase(0, 1, 1, 2)]
        [TestCase(1, 0, 2, 3)]
        [TestCase(0, 1, 3, 2)]
        [TestCase(0, 1, 2, 4)]
        [TestCase(2, 3, 0, 1)]
        [TestCase(-1, -1, 0, 0)]
        public void RejectsInvalidDays(int a, int b, int c, int d)
        {
            var left = Result(0, 1, 100m, -2m);
            var right = Result(1, 2, 200m, 3m);
            Assert.That(PeriodResultDelta.TryCalculate((profile, a, b, left),
                (profile, c, d, right), out var delta), Is.False);
            Assert.That(delta, Is.Zero);
        }

        [Test]
        public void RejectsMissingOrMismatchedContextAndOverflow()
        {
            var left = Result(0, 0, 0m, decimal.MinValue);
            var right = Result(1, 1, 0m, 1m);
            Assert.That(PeriodResultDelta.TryCalculate((profile, 0, 0, left),
                (profile, 1, 1, right), out _), Is.False);
            var normal = Result(0, 0, 0m, 1m);
            Assert.That(PeriodResultDelta.TryCalculate((profile, 0, 0, normal),
                (Guid.NewGuid(), 1, 1, right), out _), Is.False);
            Assert.That(PeriodResultDelta.TryCalculate((Guid.Empty, 0, 0, normal),
                (Guid.Empty, 1, 1, right), out _), Is.False);
            Assert.That(PeriodResultDelta.TryCalculate((profile, 0, 0, null),
                (profile, 1, 1, right), out _), Is.False);
        }
    }
}
