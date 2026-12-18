using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LaneShoePairs;
using static Game.Gameplay.LaneShoePairs.Side;
using static Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests
{
    // WORKING_VALUE: all sample IDs, sizes and quantities.
    public sealed class B5703Tests
    {
        [Test]
        public void OpeningKeepsModelsAndSizesSeparateWithSurplusLefts()
        {
            var shoes = new[] {
                ("z", "A", 40, Left), ("b", "B", 40, Right), ("a", "A", 40, Left),
                ("c", "B", 40, Left), ("r", "A", 40, Right), ("x", "A", 41, Right)
            };
            var result = Issue(Pallets, shoes, new[] { ("2", "B", 40, 1), ("1", "A", 40, 2) });
            Assert.AreEqual(Compatible, result.Status);
            Assert.AreEqual(new[] { ("2", "c", "b"), ("1", "a", "r") }, result.Result.Issued);
            Assert.AreEqual(new[] { shoes[0], shoes[5] }, result.Result.Remaining);
            Assert.AreEqual(new[] { ("1", 1) }, result.Result.Shortages);
        }

        [Test]
        public void OrdinalBothSidesAndRepeatWithoutMutatingInputs()
        {
            var shoes = new[] {
                ("a", "A", 40, Left), ("r2", "A", 40, Right),
                ("Z", "A", 40, Left), ("r10", "A", 40, Right)
            };
            var orders = new[] { ("z", "A", 40, 1), ("a", "A", 40, 1) };
            var originalShoes = shoes.Clone();
            var originalOrders = orders.Clone();
            var first = Issue(Pallets | Refrigeration, shoes, orders).Result;
            var second = Issue(Pallets, shoes, orders).Result;
            Assert.AreEqual(new[] { ("z", "Z", "r10"), ("a", "a", "r2") }, first.Issued);
            Assert.IsEmpty(first.Remaining);
            Assert.IsEmpty(first.Shortages);
            Assert.AreEqual(first.Issued, second.Issued);
            Assert.AreEqual(originalShoes, shoes);
            Assert.AreEqual(originalOrders, orders);
        }

        [Test]
        public void HugeDemandDoesNotOverflowOrReuseStock()
        {
            var result = Issue(Pallets, new[] { ("l", "A", 1, Left), ("r", "A", 1, Right) },
                new[] { ("z", "A", 1, int.MaxValue), ("a", "A", 1, int.MaxValue) }).Result;
            Assert.AreEqual(new[] { ("z", "l", "r") }, result.Issued);
            Assert.AreEqual(new[] { ("z", int.MaxValue - 1), ("a", int.MaxValue) }, result.Shortages);
        }

        [Test]
        public void NoOrdersKeepsEvenCompletePairs()
        {
            var shoes = new[] { ("l", "A", 1, Left), ("r", "A", 1, Right) };
            var result = Issue(Pallets, shoes, Array.Empty<(string, string, int, int)>()).Result;
            Assert.AreEqual(shoes, result.Remaining);
            Assert.IsEmpty(result.Issued);
        }

        [TestCase(-1, Unknown)]
        [TestCase(8, Unknown)]
        [TestCase(0, Incompatible)]
        [TestCase(2, Incompatible)]
        public void BlockedBeforeValidation(int flags, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = flags == -1 ? null : (CargoFit.Feature?)flags;
            var result = Issue(declared, null, null);
            Assert.AreEqual(expected, result.Status);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void RejectsMissingListsAndDuplicateDefinitions()
        {
            var shoe = ("s", "A", 1, Left);
            var order = ("o", "A", 1, 1);
            Assert.Throws<ArgumentNullException>(() => Issue(Pallets, null, new[] { order }));
            Assert.Throws<ArgumentNullException>(() => Issue(Pallets, new[] { shoe }, null));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, new[] { shoe, shoe }, new[] { order }));
            Assert.Throws<ArgumentException>(() => Issue(Pallets, new[] { shoe }, new[] { order, order }));
        }

        [TestCase(null, "A")]
        [TestCase(" ", "A")]
        [TestCase("s", "")]
        public void RequiresIdentifiers(string id, string model)
        {
            Assert.Throws<ArgumentException>(() => Issue(Pallets,
                new[] { (id, model, 1, Left) }, new[] { ("o", "A", 1, 1) }));
            Assert.Throws<ArgumentException>(() => Issue(Pallets,
                new[] { ("s", "A", 1, Left) }, new[] { (id, model, 1, 1) }));
        }

        [TestCase(0)]
        [TestCase(int.MinValue)]
        public void RequiresPositiveSizeAndQuantity(int bad)
        {
            var shoes = new[] { ("s", "A", 1, Left) };
            var orders = new[] { ("o", "A", 1, 1) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Issue(Pallets, new[] { ("s", "A", bad, Left) }, orders));
            Assert.Throws<ArgumentOutOfRangeException>(() => Issue(Pallets, shoes, new[] { ("o", "A", bad, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Issue(Pallets, shoes, new[] { ("o", "A", 1, bad) }));
        }

        [Test]
        public void RejectsUnknownSide()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Issue(Pallets,
                new[] { ("s", "A", 1, (Side)2) }, new[] { ("o", "A", 1, 1) }));
        }
    }
}
