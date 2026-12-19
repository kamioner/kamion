using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotAssortment;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic illustration stocks and carton sizes.
    public class B7605Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DominantIllustrationLeavesSurplus()
        {
            var input = new[] { new Stock("C", 1), new Stock("A", 10), new Stock("B", 2) };
            var result = Pack(input, 2, Pallets);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            var plan = result.Result;
            Assert.AreEqual(3, plan.CartonCount);
            CollectionAssert.AreEqual(new[] { "A", "B" }, plan.GetCarton(0));
            CollectionAssert.AreEqual(new[] { "A", "C" }, plan.GetCarton(2));
            CollectionAssert.AreEqual(new[] { new Stock("A", 7), new Stock("B", 0), new Stock("C", 0) }, plan.Remaining);
            Assert.AreEqual("C", input[0].Id);
            Assert.AreEqual(10, input[1].Count);
        }

        [Test]
        public void SpreadsPopularIllustrationsAcrossCartons()
        {
            var plan = Pack(new[] { new Stock("A", 3), new Stock("B", 3),
                new Stock("C", 2), new Stock("D", 2) }, 2, Pallets).Result;
            Assert.AreEqual(5, plan.CartonCount);
            var expected = new[] { "AB", "AC", "AC", "BD", "BD" };
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], string.Concat(plan.GetCarton(i)));
            foreach (var item in plan.Remaining) Assert.AreEqual(0, item.Count);
        }

        [Test]
        public void InsufficientDiversityPreservesStock()
        {
            var input = new[] { new Stock("A", 5), new Stock("B", 0) };
            var plan = Pack(input, 2, Pallets).Result;
            Assert.AreEqual(0, plan.CartonCount);
            CollectionAssert.AreEqual(input, plan.Remaining);
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.GetCarton(0));
            Assert.AreEqual(0, Pack(Array.Empty<Stock>(), 1, Pallets).Result.CartonCount);
        }

        [Test]
        public void OrdinalTieBreak()
        {
            var plan = Pack(new[] { new Stock("a", 1), new Stock("Z", 1), new Stock("A", 1) }, 2, Pallets).Result;
            CollectionAssert.AreEqual(new[] { "A", "Z" }, plan.GetCarton(0));
            Assert.AreEqual(new Stock("a", 1), plan.Remaining[2]);
        }

        [Test]
        public void LargeStockSupportsLastCarton()
        {
            var plan = Pack(new[] { new Stock("A", int.MaxValue), new Stock("B", int.MaxValue) }, 1, Pallets).Result;
            Assert.AreEqual(2L * int.MaxValue, plan.CartonCount);
            Assert.AreEqual("B", plan.GetCarton(plan.CartonCount - 1)[0]);
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.GetCarton(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => plan.GetCarton(plan.CartonCount));
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Pack(null, 1, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(Array.Empty<Stock>(), 0, Pallets));
            Assert.Throws<ArgumentOutOfRangeException>(() => Pack(new[] { new Stock("A", -1) }, 1, Pallets));
            Assert.Throws<ArgumentException>(() => Pack(new[] { new Stock("A", 1), new Stock("A", 0) }, 1, Pallets));
            foreach (string id in new[] { null, "", " ", " A" })
                Assert.Throws<ArgumentException>(() => Pack(new[] { new Stock(id, 1) }, 1, Pallets));
        }

        [Test]
        public void MissingDeclaration()
        {
            var result = Pack(new[] { new Stock("A", 1) }, 1, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void NoPalletSupport()
        {
            var result = Pack(new[] { new Stock("A", 1) }, 1, CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, result.Status);
            Assert.IsNull(result.Result);
        }
    }
}
