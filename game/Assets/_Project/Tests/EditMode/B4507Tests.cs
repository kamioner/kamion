using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.OrchestraDock;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes.
    public class B4507Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Ramp A = new Ramp("A", 10, 40);

        [Test]
        public void MergesUnsortedNestedAndTouchingBlocksUntilExactClose()
        {
            var blocks = new[] { new Slot("A", 25, 30), new Slot("A", 10, 21),
                new Slot("A", 15, 17), new Slot("A", 19, 25) };
            var original = (Slot[])blocks.Clone();
            var result = FindEarliest(Pallets, 8, 10, new[] { A }, blocks);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new Slot("A", 30, 40), result.Plan.Value);
            CollectionAssert.AreEqual(original, blocks);
        }

        [Test]
        public void IndependentRampsAndOrdinalTieAtArrival()
        {
            var ramps = new[] { new Ramp("a", 0, 60), A, new Ramp("B", 0, 50) };
            var blocks = new[] { new Slot("A", 0, 40), new Slot("B", 20, 50) };
            var result = FindEarliest(Pallets, 15, 5, ramps, blocks);
            Assert.AreEqual(new Slot("B", 15, 20), result.Plan.Value);
            Assert.AreEqual("a", ramps[0].Id);
        }

        [Test]
        public void EarlierOpeningWinsAcrossMidnight()
        {
            var ramps = new[] { new Ramp("A", 1440, 1500), new Ramp("Z", 1435, 1445) };
            var result = FindEarliest(Pallets, 1420, 10, ramps, Array.Empty<Slot>());
            Assert.AreEqual(new Slot("Z", 1435, 1445), result.Plan.Value);
        }

        [Test]
        public void CannotCombineShortGaps()
        {
            var result = FindEarliest(Pallets, 10, 11, new[] { A }, new[] { new Slot("A", 20, 30) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
            Assert.IsFalse(FindEarliest(Pallets, 0, 1, Array.Empty<Ramp>(), Array.Empty<Slot>()).Plan.HasValue);
        }

        [Test]
        public void NoWrapAtMaximumMinute()
        {
            const long end = long.MaxValue;
            var ramps = new[] { new Ramp("A", 0, end) };
            Assert.AreEqual(end, FindEarliest(Pallets, end - 1, 1, ramps, Array.Empty<Slot>()).Plan.Value.End);
            Assert.IsFalse(FindEarliest(Pallets, end - 1, 2, ramps, Array.Empty<Slot>()).Plan.HasValue);
        }

        [Test]
        public void UnknownSkipsSchedule()
        {
            var result = FindEarliest(null, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [Test]
        public void IncompatibleSkipsSchedule()
        {
            var result = FindEarliest(CargoFit.Feature.None, -1, 0, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsFalse(result.Plan.HasValue);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReferences()
        {
            var empty = Array.Empty<Slot>();
            Assert.Throws<ArgumentException>(() => FindEarliest(Pallets, 0, 1, new[] { A, A }, empty));
            Assert.Throws<ArgumentException>(() => FindEarliest(Pallets, 0, 1, new[] { new Ramp(" ", 0, 1) }, empty));
            Assert.Throws<ArgumentException>(() => FindEarliest(Pallets, 0, 1, new[] { A }, new[] { new Slot("X", 0, 1) }));
            Assert.Throws<ArgumentNullException>(() => FindEarliest(Pallets, 0, 1, null, empty));
            Assert.Throws<ArgumentNullException>(() => FindEarliest(Pallets, 0, 1, new[] { A }, null));
        }

        [Test]
        public void RejectsInvalidMinutes()
        {
            var ramps = new[] { A };
            var empty = Array.Empty<Slot>();
            Assert.Throws<ArgumentOutOfRangeException>(() => FindEarliest(Pallets, -1, 1, ramps, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => FindEarliest(Pallets, 0, 0, ramps, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => FindEarliest(Pallets, 0, 1, new[] { new Ramp("A", 2, 1) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => FindEarliest(Pallets, 0, 1, ramps, new[] { new Slot("A", 2, 2) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => FindEarliest(Pallets, 0, 1, ramps, new[] { new Slot("A", -1, 2) }));
        }
    }
}
