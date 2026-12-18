using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.WindowRackBalance;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses in grams.
    public class B4604Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ExistingLoadChangesCutWithoutReordering()
        {
            var queue = new[] { new Window("z", 3), new Window("A", 4), new Window("a", 5) };
            var original = (Window[])queue.Clone();
            var result = Find(Pallets | CargoFit.Feature.Refrigeration,
                new Side(7, 20), new Side(1, 20), queue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            var plan = result.Best.Value;
            Assert.AreEqual(1, plan.Cut);
            Assert.AreEqual(10L, plan.LeftGrams);
            Assert.AreEqual(10L, plan.RightGrams);
            Assert.AreEqual(0L, plan.DifferenceGrams);
            CollectionAssert.AreEqual(original, queue);
        }

        [Test]
        public void EmptyPrefixWinsTie()
        {
            var plan = Find(Pallets, new Side(0, 5), new Side(0, 5),
                new[] { new Window("x", 5) }).Best.Value;
            Assert.AreEqual(0, plan.Cut);
            Assert.AreEqual(5L, plan.DifferenceGrams);
        }

        [Test]
        public void LeftLimitForcesEmptyPrefix()
        {
            Assert.AreEqual(0, Find(Pallets, new Side(0, 2), new Side(0, 6),
                new[] { new Window("x", 3), new Window("y", 3) }).Best.Value.Cut);
        }

        [Test]
        public void RightLimitForcesEmptySuffix()
        {
            Assert.AreEqual(2, Find(Pallets, new Side(0, 6), new Side(0, 2),
                new[] { new Window("x", 3), new Window("y", 3) }).Best.Value.Cut);
        }

        [Test]
        public void EmptyQueueKeepsCurrentMass()
        {
            var plan = Find(Pallets, new Side(0, 0), new Side(7, 7), Array.Empty<Window>()).Best.Value;
            Assert.AreEqual(0, plan.Cut);
            Assert.AreEqual(7L, plan.DifferenceGrams);
        }

        [Test]
        public void CannotSwapWindowsToFit()
        {
            var result = Find(Pallets, new Side(0, 3), new Side(0, 5),
                new[] { new Window("z", 5), new Window("a", 3) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void AlreadyOverloaded()
        {
            Assert.IsNull(Find(Pallets, new Side(1, 0), default, Array.Empty<Window>()).Best);
        }

        [Test]
        public void CombinedMassCanExceedLong()
        {
            var full = new Side(0, long.MaxValue);
            var queue = new[] { new Window("a", long.MaxValue), new Window("b", long.MaxValue) };
            var plan = Find(Pallets, full, full, queue).Best.Value;
            Assert.AreEqual(1, plan.Cut);
            Assert.AreEqual(long.MaxValue, plan.LeftGrams);
            Assert.AreEqual(0L, plan.DifferenceGrams);
            Assert.IsNull(Find(Pallets, full, new Side(1, long.MaxValue), queue).Best);
        }

        [Test]
        public void MissingDeclarationSkipsQueue()
        {
            var result = Find(null, default, default, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Verdict);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void NoPalletsSkipsQueue()
        {
            var result = Find(CargoFit.Feature.None, default, default, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Verdict);
            Assert.IsNull(result.Best);
        }

        [Test]
        public void RejectsMissingAndDuplicateIdsEvenWhenNoCutFits()
        {
            var x = new Window("x", 1);
            Assert.Throws<ArgumentNullException>(() => Find(Pallets, default, default, null));
            Assert.Throws<ArgumentException>(() => Find(Pallets, default, default, new[] { new Window(" ", 1) }));
            Assert.Throws<ArgumentException>(() => Find(Pallets, default, default, new[] { x, x }));
        }

        [Test]
        public void RejectsInvalidMasses()
        {
            var empty = Array.Empty<Window>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Pallets, new Side(-1, 1), default, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Pallets, default, new Side(0, -1), empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Pallets, default, default, new[] { new Window("x", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Find(Pallets, default, default, new[] { new Window("x", -1) }));
        }
    }
}
