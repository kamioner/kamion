using System;
using Game.Gameplay;
using NUnit.Framework;
using House = Game.Gameplay.LinenShortage.Guesthouse;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample quantities and simulation minutes.
    public class B3702Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(0, 0, 0, 0, 0)]
        [TestCase(1, 1, 0, 0, 0)]
        [TestCase(3, 1, 1, 1, 0)]
        [TestCase(4, 1, 2, 1, 0)]
        [TestCase(9, 1, 3, 3, 2)]
        public void RoundsSkipSatisfiedAndBreakTiesOrdinally(int stock, int first, int upper,
            int lower, int leftover)
        {
            var input = new[] { new House("a", 30, 3), new House("z", 10, 1),
                new House("Z", 30, 3), new House("empty", 0, 0) };
            var original = (House[])input.Clone();
            var result = LinenShortage.Allocate(Pallets, stock, input);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(first, result.Allocation["z"]);
            Assert.AreEqual(upper, result.Allocation["Z"]);
            Assert.AreEqual(lower, result.Allocation["a"]);
            Assert.AreEqual(0, result.Allocation["empty"]);
            Assert.AreEqual(leftover, result.Remaining);
            CollectionAssert.AreEqual(original, input);
        }

        [Test]
        public void EmptyRouteKeepsStock()
        {
            var result = LinenShortage.Allocate(Pallets, 5, Array.Empty<House>());
            Assert.AreEqual(0, result.Allocation.Count);
            Assert.AreEqual(5, result.Remaining);
        }

        [Test]
        public void DemandCanExceedIntMax()
        {
            const int max = int.MaxValue;
            var result = LinenShortage.Allocate(Pallets, max,
                new[] { new House("A", max, max), new House("B", 0, max) });
            Assert.AreEqual(max / 2, result.Allocation["A"]);
            Assert.AreEqual(max / 2 + 1, result.Allocation["B"]);
            Assert.AreEqual(0, result.Remaining);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void CargoGatePrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var result = LinenShortage.Allocate(declared, -1, null);
            Assert.AreEqual(expected, result.Verdict);
            Assert.IsNull(result.Allocation);
            Assert.IsNull(result.Remaining);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("A")]
        public void RejectsMissingOrRepeatedId(string id)
        {
            Assert.Throws<ArgumentException>(() => LinenShortage.Allocate(Pallets, 0,
                new[] { new House("A", 0, 1), new House(id, 1, 2) }));
        }

        [Test]
        public void RejectsMissingRoute()
        {
            Assert.Throws<ArgumentNullException>(() => LinenShortage.Allocate(Pallets, 1, null));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void RejectsNegativeValues(int stock, int minute, int demand)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LinenShortage.Allocate(Pallets,
                stock, new[] { new House("A", minute, demand) }));
        }
    }
}
