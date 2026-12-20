using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BrassScoreLotOrder;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional lots and orchestra requests.
    public class B10904Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockAndOrdinalTieBreakInRegistrationOrder()
        {
            var lots = new[]
            {
                new Lot("a", "Marsz", "B", 8), new Lot("Z", "Marsz", "B", 8),
                new Lot("C", "Marsz", "B", 5), new Lot("D", "Marsz", "F", 4),
                new Lot("E", "Polka", "B", 4)
            };
            var requests = new[]
            {
                new Request("O3", "Marsz", "B", 4), new Request("O2", "Marsz", "B", 6),
                new Request("O1", "Marsz", "B", 2), new Request("O5", "Marsz", "B", 9),
                new Request("O4", "Marsz", "B", 1), new Request("O0", "marsz", "B", 1)
            };
            var result = Allocate(Pallets, lots, requests);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            CollectionAssert.AreEqual(new[] { ("O3", "C"), ("O2", "Z"), ("O1", "Z"), ("O4", "C") },
                result.Allocation.Issued);
            CollectionAssert.AreEqual(new[] { "O5", "O0" }, result.Allocation.Unfulfilled);
        }

        [Test]
        public void FailedRequestConsumesNeitherLot()
        {
            var lots = new[] { new Lot("A", "M", "F", 3), new Lot("B", "M", "F", 2) };
            var requests = new[]
            {
                new Request("Z", "M", "F", 5), new Request("Y", "M", "F", 3),
                new Request("X", "M", "F", 2)
            };
            var result = Allocate(Pallets, lots, requests).Allocation;
            CollectionAssert.AreEqual(new[] { "Z" }, result.Unfulfilled);
            CollectionAssert.AreEqual(new[] { ("Y", "A"), ("X", "B") }, result.Issued);
        }

        [Test]
        public void GatesBeforeReadingInputs()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            var blocked = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Allocation);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var l = new Lot("L", "M", "F", 1);
            var r = new Request("R", "M", "F", 1);
            var lots = new[] { l };
            var requests = new[] { r };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, requests));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { l, l }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { r, r }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot(" ", "M", "F", 1) }, requests));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("R", null, "F", 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("L", "M", "", 1) }, requests));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { new Lot("L", "M", "F", -1) }, requests));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, lots, new[] { new Request("R", "M", "F", 0) }));
        }

        [Test]
        public void RepeatsWithoutMutatingInputsAtIntLimit()
        {
            var lots = new[] { new Lot("A", "M", "F", int.MaxValue), new Lot("B", "M", "F", 1) };
            var requests = new[] { new Request("R", "M", "F", int.MaxValue), new Request("S", "M", "F", 2) };
            var first = Allocate(Pallets, lots, requests).Allocation;
            var second = Allocate(Pallets, lots, requests).Allocation;
            CollectionAssert.AreEqual(new[] { ("R", "A") }, first.Issued);
            CollectionAssert.AreEqual(new[] { "S" }, first.Unfulfilled);
            CollectionAssert.AreEqual(first.Issued, second.Issued);
            CollectionAssert.AreEqual(first.Unfulfilled, second.Unfulfilled);
            Assert.AreEqual(int.MaxValue, lots[0].Sets);
            Assert.AreEqual(int.MaxValue, requests[0].Sets);
        }
    }
}
