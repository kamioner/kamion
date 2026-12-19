using System;
using Game.Gameplay;
using NUnit.Framework;
using Corners = Game.Gameplay.KilnTileCorners;
using Pattern = Game.Gameplay.KilnTileCorners.Pattern;

namespace Game.Tests.EditMode
{
    public class B7102Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        // WORKING_VALUE: ordered pairs, left/right stock, complete/used pairs,
        // missing left/right, unused left/right.
        [TestCase(3, 3, 3, 3, 3, 0, 0, 0, 0)]
        [TestCase(2, 5, 4, 4, 2, 0, 0, 3, 2)]
        [TestCase(4, 2, 1, 1, 1, 2, 3, 1, 0)]
        [TestCase(2, 0, 0, 0, 0, 2, 2, 0, 0)]
        [TestCase(0, 2, 3, 2, 0, 0, 0, 2, 3)]
        public void BalancesEachSide(int order, int left, int right, int complete, int used,
            int missingLeft, int missingRight, int unusedLeft, int unusedRight)
        {
            var check = Corners.Check(Pallets | CargoFit.Feature.Refrigeration,
                new[] { new Pattern("A", order, left, right) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, check.Status);
            Assert.AreEqual(order == used, check.Result.Fulfilled);
            Assert.AreEqual(used, check.Result.UsedPairs);
            var row = check.Result.Patterns[0];
            Assert.AreEqual(complete, row.CompletePairs);
            Assert.AreEqual(used, row.UsedPairs);
            Assert.AreEqual(missingLeft, row.MissingLeft);
            Assert.AreEqual(missingRight, row.MissingRight);
            Assert.AreEqual(unusedLeft, row.UnusedLeft);
            Assert.AreEqual(unusedRight, row.UnusedRight);
        }

        [Test]
        public void OppositeSurplusesStaySeparateAndRepeatInInputOrder()
        {
            var input = new[] { new Pattern("a", 2, 4, 0), new Pattern("A", 2, 0, 4) };
            var original = (Pattern[])input.Clone();
            var first = Corners.Check(Pallets, input).Result;
            var second = Corners.Check(Pallets, input).Result;
            Assert.IsFalse(first.Fulfilled);
            Assert.AreEqual(0, first.UsedPairs);
            Assert.AreEqual("a", first.Patterns[0].Id);
            Assert.AreEqual(2, first.Patterns[0].MissingRight);
            Assert.AreEqual(4, first.Patterns[0].UnusedLeft);
            Assert.AreEqual("A", first.Patterns[1].Id);
            Assert.AreEqual(2, first.Patterns[1].MissingLeft);
            Assert.AreEqual(4, first.Patterns[1].UnusedRight);
            CollectionAssert.AreEqual(original, input);
            CollectionAssert.AreEqual(first.Patterns, second.Patterns);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void ChecksVehicleFirst(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var check = Corners.Check(declared, null);
            Assert.AreEqual(expected, check.Status);
            Assert.IsNull(check.Result);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase(" A")]
        [TestCase("A")]
        public void RejectsBadOrDuplicateId(string id)
        {
            Assert.Throws<ArgumentException>(() => Corners.Check(Pallets,
                new[] { new Pattern("A", 1, 1, 1), new Pattern(id, 1, 1, 1) }));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void RejectsNegativeCounts(int order, int left, int right)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Corners.Check(Pallets,
                new[] { new Pattern("A", order, left, right) }));
        }

        [Test]
        public void EmptyOrderIsFulfilledButNullIsInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => Corners.Check(Pallets, null));
            var result = Corners.Check(Pallets, Array.Empty<Pattern>()).Result;
            Assert.IsTrue(result.Fulfilled);
            Assert.AreEqual(0, result.Patterns.Count);
            Assert.AreEqual(0, result.UsedPairs);
        }

        [Test]
        public void ChecksTotalAtLongBoundary()
        {
            const long max = long.MaxValue;
            var full = new Pattern("A", max, max, max);
            Assert.AreEqual(max, Corners.Check(Pallets, new[] { full }).Result.UsedPairs);
            Assert.Throws<OverflowException>(() => Corners.Check(Pallets,
                new[] { full, new Pattern("B", 1, 1, 1) }));
        }
    }
}
