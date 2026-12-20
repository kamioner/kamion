using System;
using Game.Gameplay;
using NUnit.Framework;
using Crate = Game.Gameplay.DomeStack.Crate;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample masses and capacities are in grams.
    public class B6605Tests
    {
        [Test]
        public void EqualityAndZeroLimitOnTopAreSafe()
        {
            var check = DomeStack.Check(new[] {
                new Crate("base", 10, 7), new Crate("frame", 4, 5), new Crate("lens", 3, 0)
            }, Feature.Pallets | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, check.Status);
            Assert.IsTrue(check.Result.IsSafe);
            Assert.IsEmpty(check.Result.OverloadedIds);
            var rows = check.Result.BottomToTop;
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(7L, rows[0].AboveG);
            Assert.AreEqual(0L, rows[0].ExcessG);
            Assert.AreEqual(3L, rows[1].AboveG);
            Assert.AreEqual(0L, rows[2].AboveG);
            Assert.AreEqual(0L, rows[2].ExcessG);
        }

        [Test]
        public void CombinedLoadPreservesOrderAndInputAcrossCalls()
        {
            var stack = new[] { new Crate("z", 10, 5), new Crate("a", 4, 0), new Crate("A", 3, 0) };
            var original = (Crate[])stack.Clone();
            var first = DomeStack.Check(stack, Feature.Pallets).Result;
            var second = DomeStack.Check(stack, Feature.Pallets).Result;
            Assert.IsFalse(first.IsSafe);
            CollectionAssert.AreEqual(new[] { "z", "a" }, first.OverloadedIds);
            Assert.AreEqual("z", first.BottomToTop[0].Id);
            Assert.AreEqual(7L, first.BottomToTop[0].AboveG);
            Assert.AreEqual(2L, first.BottomToTop[0].ExcessG);
            Assert.AreEqual(3L, first.BottomToTop[1].ExcessG);
            CollectionAssert.AreEqual(original, stack);
            CollectionAssert.AreEqual(first.BottomToTop, second.BottomToTop);
            CollectionAssert.AreEqual(first.OverloadedIds, second.OverloadedIds);
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(9, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        [TestCase(2, Verdict.Incompatible)]
        public void GateSkipsOperation(int flags, Verdict expected)
        {
            Feature? declared = flags == -1 ? (Feature?)null : (Feature)flags;
            var check = DomeStack.Check(null, declared);
            Assert.AreEqual(expected, check.Status);
            Assert.IsNull(check.Result);
        }

        [Test]
        public void RejectsMissingStackAndDuplicateDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => DomeStack.Check(null, Feature.Pallets));
            Assert.Throws<ArgumentException>(() => DomeStack.Check(Array.Empty<Crate>(), Feature.Pallets));
            Assert.Throws<ArgumentException>(() => DomeStack.Check(
                new[] { new Crate("x", 1, 0), new Crate("x", 2, 1) }, Feature.Pallets));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" x")]
        public void InvalidId(string id)
        {
            Assert.Throws<ArgumentException>(() => DomeStack.Check(new[] { new Crate(id, 1, 0) }, Feature.Pallets));
        }

        [TestCase(0, 0)]
        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        public void InvalidRange(int mass, int capacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DomeStack.Check(
                new[] { new Crate("x", mass, capacity) }, Feature.Pallets));
        }

        [Test]
        public void OnlyMassAboveMustFitInLong()
        {
            var bottom = new Crate("base", 1, long.MaxValue);
            var top = new Crate("lens", long.MaxValue, 0);
            var result = DomeStack.Check(new[] { bottom, top }, Feature.Pallets).Result;
            Assert.AreEqual(long.MaxValue, result.BottomToTop[0].AboveG);
            Assert.IsTrue(result.IsSafe);
            Assert.Throws<OverflowException>(() => DomeStack.Check(
                new[] { bottom, new Crate("frame", 1, 0), top }, Feature.Pallets));
        }
    }
}
