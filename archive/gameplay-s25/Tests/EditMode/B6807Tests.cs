using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.BerryDoorTime;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic stop and door events in simulation minutes.
    public class B6807Tests
    {
        private const Feature Both = Feature.Pallets | Feature.Refrigeration;

        private static Opening L(string id, long from, long to) => new Opening(id, Wing.Left, from, to);
        private static Opening R(string id, long from, long to) => new Opening(id, Wing.Right, from, to);

        private static void Check(long from, long to, long total, long longest, params Opening[] events)
        {
            var result = Measure(from, to, events, Both);
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(total, result.TotalMinutes);
            Assert.AreEqual(longest, result.LongestMinutes);
        }

        [Test]
        public void ClipsBothEndsAndCountsOverlapOnce()
        {
            Check(10, 40, 23, 15, R("c", 32, 50), L("a", 5, 20), R("b", 15, 25));
        }

        [Test]
        public void ContainedOpeningCannotShortenRun()
        {
            Check(0, 30, 25, 25, L("a", 0, 20), R("b", 4, 6), R("c", 18, 25));
        }

        [Test]
        public void TouchAcrossMidnightKeepsContinuity()
        {
            Check(1430, 1450, 20, 20, R("b", 1440, 1450), L("a", 1430, 1440));
        }

        [Test]
        public void OutsideAndBoundaryContactsContributeNothing()
        {
            Check(10, 20, 0, 0, L("a", 0, 10), R("b", 20, 25), L("c", 30, 40));
        }

        [Test]
        public void NoOpenings() => Check(0, 10, 0, 0);

        [Test]
        public void FullRangeDoesNotOverflow()
        {
            Check(0, long.MaxValue, long.MaxValue, long.MaxValue,
                R("x", 0, long.MaxValue), L("X", 0, long.MaxValue));
        }

        [Test]
        public void RepeatableWithoutSortingInput()
        {
            var events = new[] { R("z", 8, 12), L("a", 1, 7), L("b", 1, 4) };
            var original = (Opening[])events.Clone();
            Check(0, 12, 10, 6, events);
            Check(0, 12, 10, 6, events);
            CollectionAssert.AreEqual(original, events);
            Array.Reverse(events);
            Check(0, 12, 10, 6, events);
        }

        [Test]
        public void InvalidStopOrCollection()
        {
            var empty = Array.Empty<Opening>();
            Assert.Throws<ArgumentNullException>(() => Measure(1, 2, null, Both));
            Assert.Throws<ArgumentOutOfRangeException>(() => Measure(long.MinValue, 2, empty, Both));
            Assert.Throws<ArgumentOutOfRangeException>(() => Measure(2, 2, empty, Both));
            Assert.Throws<ArgumentOutOfRangeException>(() => Measure(3, 2, empty, Both));
        }

        [Test]
        public void InvalidEventsEvenOutsideStop()
        {
            void Invalid(params Opening[] events) =>
                Assert.Throws<ArgumentException>(() => Measure(10, 20, events, Both));
            Invalid(L(null, 1, 2));
            Invalid(R(" ", 1, 2));
            Invalid(L("a", 1, 2), R("a", 3, 4));
            Invalid(new Opening("a", (Wing)2, 1, 2));
            Invalid(L("a", -1, 2));
            Invalid(R("a", 2, 2));
            Invalid(L("a", 3, 2));
        }

        private static void Blocked(Feature? declared, Verdict status, params Feature[] missing)
        {
            var result = Measure(0, 10, new[] { L("a", 1, 5) }, declared);
            Assert.AreEqual(status, result.Status);
            CollectionAssert.AreEqual(missing, result.Missing);
            Assert.IsNull(result.TotalMinutes);
            Assert.IsNull(result.LongestMinutes);
        }

        [Test]
        public void MissingDeclaration() => Blocked(null, Verdict.Unknown);

        [Test]
        public void UnknownFlag() => Blocked(Both | (Feature)8, Verdict.Unknown);

        [Test]
        public void MissingPallets() => Blocked(Feature.Refrigeration, Verdict.Incompatible, Feature.Pallets);

        [Test]
        public void MissingRefrigeration() => Blocked(Feature.Pallets, Verdict.Incompatible, Feature.Refrigeration);

        [Test]
        public void MissingBoth() => Blocked(Feature.None, Verdict.Incompatible, Feature.Pallets, Feature.Refrigeration);
    }
}
