using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchardBareRootClock;
using static Game.Gameplay.CargoFit;

namespace Game.Tests
{
    // WORKING_VALUE: simulation minutes and contract limits.
    public sealed class B8109Tests
    {
        const Feature Pallets = Feature.Pallets;

        [Test]
        public void TwoIntervalsExcludeCoveredGap()
        {
            var changes = new[] { new Change(10, true), new Change(14, false),
                                  new Change(30, true), new Change(35, false) };
            var result = Evaluate(Pallets, changes, 40, 6);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Status.LimitExceeded, result.State);
            Assert.AreEqual(9L, result.ExposedMinutes);
            Assert.AreEqual(33L, result.FirstOverLimitMinute);
        }

        [Test]
        public void OpenAtReceiptAcrossMidnight()
        {
            var result = Evaluate(Pallets, new[] { new Change(1439, true) }, 1442, 2);
            Assert.AreEqual(3L, result.ExposedMinutes);
            Assert.AreEqual(1442L, result.FirstOverLimitMinute);
        }

        [Test]
        public void ExactLimitIsAllowed()
        {
            var result = Evaluate(Pallets, new[] { new Change(2, true) }, 7, 5);
            Assert.AreEqual(Status.WithinLimit, result.State);
            Assert.AreEqual(5L, result.ExposedMinutes);
            Assert.IsNull(result.FirstOverLimitMinute);
        }

        [Test]
        public void InitiallyCovered()
        {
            var result = Evaluate(Pallets, new Change[0], 10, 0);
            Assert.AreEqual(0L, result.ExposedMinutes);
            Assert.AreEqual(Status.WithinLimit, result.State);
        }

        [Test]
        public void EqualTimesKeepOrderAndFirstBreachIsStable()
        {
            var changes = new[] { new Change(0, true), new Change(2, false), new Change(2, true) };
            var copy = (Change[])changes.Clone();
            var result = Evaluate(Pallets, changes, 5, 0);
            Assert.AreEqual(1L, result.FirstOverLimitMinute);
            Assert.AreEqual(5L, result.ExposedMinutes);
            Assert.AreEqual(result, Evaluate(Pallets, changes, 5, 0));
            CollectionAssert.AreEqual(copy, changes);
        }

        [Test]
        public void LongBoundary()
        {
            var changes = new[] { new Change(0, true) };
            var result = Evaluate(Pallets, changes, long.MaxValue, long.MaxValue - 1);
            Assert.AreEqual(long.MaxValue, result.ExposedMinutes);
            Assert.AreEqual(long.MaxValue, result.FirstOverLimitMinute);
            Assert.IsNull(Evaluate(Pallets, changes, long.MaxValue, long.MaxValue).FirstOverLimitMinute);
        }

        [Test]
        public void RepeatedUncoverDiscardsPartialResult()
        {
            Invalid(new[] { new Change(0, true), new Change(1, false),
                            new Change(2, true), new Change(3, true) });
            Invalid(new[] { new Change(0, false) });
        }

        [Test]
        public void InvalidTimeline()
        {
            Invalid(null);
            Invalid(new Change[0], -1);
            Invalid(new Change[0], 5, -1);
            Invalid(new[] { new Change(-1, true) });
            Invalid(new[] { new Change(6, true) });
            Invalid(new[] { new Change(4, true), new Change(3, false) });
        }

        static void Invalid(Change[] changes, long receipt = 5, long limit = 0)
        {
            var result = Evaluate(Pallets, changes, receipt, limit);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.IsNull(result.ExposedMinutes);
            Assert.IsNull(result.FirstOverLimitMinute);
        }

        [Test]
        public void CargoFitPrecedesTimeline()
        {
            Blocked(null, Verdict.Unknown);
            Blocked((Feature)8, Verdict.Unknown);
            Blocked(Feature.Refrigeration, Verdict.Incompatible);
        }

        static void Blocked(Feature? declared, Verdict expected)
        {
            var result = Evaluate(declared, null, -1, -1);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Status.NotEvaluated, result.State);
            Assert.IsNull(result.ExposedMinutes);
            Assert.IsNull(result.FirstOverLimitMinute);
        }
    }
}
