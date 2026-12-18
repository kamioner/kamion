using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LanePinSets;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic series, lanes and pin counts.
    public class B5701Tests
    {
        [Test]
        public void InputOrderAndRepeatability()
        {
            var stock = new[] { ("A", 12), ("a", 3) };
            var lanes = new[] { ("Z", "A", 10), ("A", "A", 10), ("a", "A", 2), ("B", "a", 1) };
            var first = Allocate(Pallets | Refrigeration, stock, lanes);
            Assert.AreEqual(Compatible, first.Status);
            var result = first.Allocation;
            Assert.AreEqual(4, result.Lanes.Count);
            Assert.AreEqual(("Z", "A", 10, 0), result.Lanes[0]);
            Assert.AreEqual(("A", "A", 0, 8), result.Lanes[1]);
            Assert.AreEqual(("a", "A", 2, 0), result.Lanes[2]);
            Assert.AreEqual(("B", "a", 1, 0), result.Lanes[3]);
            Assert.AreEqual(0, result.Remaining["A"]);
            Assert.AreEqual(2, result.Remaining["a"]);
            var again = Allocate(Pallets | Refrigeration, stock, lanes).Allocation;
            Assert.AreEqual(result.Lanes, again.Lanes);
            Assert.AreEqual(result.Remaining, again.Remaining);
            Assert.AreEqual(new[] { ("A", 12), ("a", 3) }, stock);
            Assert.AreEqual(new[] { ("Z", "A", 10), ("A", "A", 10), ("a", "A", 2), ("B", "a", 1) }, lanes);
        }

        [Test]
        public void TwoPartialSeriesNeverCombine()
        {
            var result = Allocate(Pallets, new[] { ("A", 6), ("B", 4) },
                new[] { ("X", "A", 10), ("Y", "B", 10) }).Allocation;
            Assert.AreEqual(("X", "A", 0, 4), result.Lanes[0]);
            Assert.AreEqual(("Y", "B", 0, 6), result.Lanes[1]);
            Assert.AreEqual(6, result.Remaining["A"]);
            Assert.AreEqual(4, result.Remaining["B"]);
        }

        [Test]
        public void IndependentCountsCannotOverflowBySummation()
        {
            const int max = int.MaxValue;
            var result = Allocate(Pallets, new[] { ("A", max), ("B", max), ("C", 0) },
                new[] { ("X", "A", max), ("Y", "A", max), ("Z", "C", max) }).Allocation;
            Assert.AreEqual(("X", "A", max, 0), result.Lanes[0]);
            Assert.AreEqual(("Y", "A", 0, max), result.Lanes[1]);
            Assert.AreEqual(("Z", "C", 0, max), result.Lanes[2]);
            Assert.AreEqual(0, result.Remaining["A"]);
            Assert.AreEqual(max, result.Remaining["B"]);
        }

        [Test]
        public void EmptyDelivery()
        {
            var result = Allocate(Pallets, Array.Empty<(string, int)>(), Array.Empty<(string, string, int)>()).Allocation;
            Assert.AreEqual(0, result.Lanes.Count);
            Assert.AreEqual(0, result.Remaining.Count);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual(Unknown, Allocate(null, null, null).Status);
            Assert.IsNull(Allocate(null, null, null).Allocation);
            Assert.AreEqual(Unknown, Allocate((CargoFit.Feature)9, null, null).Status);
            Assert.IsNull(Allocate((CargoFit.Feature)9, null, null).Allocation);
            Assert.AreEqual(Incompatible, Allocate(None, null, null).Status);
            Assert.IsNull(Allocate(None, null, null).Allocation);
            Assert.AreEqual(Incompatible, Allocate(LooseBulk, null, null).Status);
            Assert.IsNull(Allocate(LooseBulk, null, null).Allocation);
        }

        [Test]
        public void RejectMissingOrDuplicateDefinitions()
        {
            var stock = new[] { ("A", 1) };
            var lanes = new[] { ("X", "A", 1) };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, lanes));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, stock, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { ((string)null, 1) }, lanes));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { ("A", 1), ("A", 1) }, lanes));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { (" ", "A", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { ("X", "", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { ("X", "a", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, stock, new[] { lanes[0], lanes[0] }));
            Assert.AreEqual(("A", 1), stock[0]);
        }

        [Test]
        public void RejectInvalidCounts()
        {
            var stock = new[] { ("A", 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { ("A", -1) }, new[] { ("X", "A", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, stock, new[] { ("X", "A", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, stock, new[] { ("X", "A", int.MinValue) }));
        }
    }
}
