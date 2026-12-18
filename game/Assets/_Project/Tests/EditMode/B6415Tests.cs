using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.PrintFreight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample rates, volumes and IDs are test fixtures.
    public class B6415Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        const Operation D = Operation.Delivery;
        const Operation P = Operation.Pickup;
        static readonly (string, Operation)[] Empty = Array.Empty<(string, Operation)>();

        [Test]
        public void ChargesOncePerOperationAndOrdinalId()
        {
            var events = new[] { ("b", P), ("A", D), ("b", D), ("b", P), ("A", D), ("B", P) };
            var before = events.Clone();
            var quote = Quote(Pallets | CargoFit.Feature.LooseBulk, true, events, 900, 80, 35, 1250, 602);
            Assert.AreEqual(CargoFit.Verdict.Compatible, quote.Fit);
            var result = quote.Result;
            Assert.AreEqual(2, result.Deliveries);
            Assert.AreEqual(2, result.Pickups);
            Assert.AreEqual(900L, result.BaseGr);
            Assert.AreEqual(160L, result.DeliveryGr);
            Assert.AreEqual(70L, result.PickupGr);
            Assert.AreEqual(1130L, result.RevenueGr);
            Assert.AreEqual(753L, result.FuelGr);
            Assert.AreEqual(377L, result.NetGr);
            Assert.AreEqual(377L, Quote(Pallets, true, events, 900, 80, 35, 1250, 602).Result.NetGr);
            Assert.AreEqual(before, events);
        }

        [Test]
        public void OpenTripHasNoSettlement()
        {
            var quote = Quote(Pallets, false, new[] { ("a", D) }, 100, 10, 5, 200, 500);
            Assert.AreEqual(CargoFit.Verdict.Compatible, quote.Fit);
            Assert.IsNull(quote.Result);
        }

        [Test]
        public void MissingOrUnsupportedDeclarationBlocksSettlement()
        {
            CheckBlocked(null, CargoFit.Verdict.Unknown);
            CheckBlocked((CargoFit.Feature)8, CargoFit.Verdict.Unknown);
            CheckBlocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            CheckBlocked(CargoFit.Feature.Refrigeration, CargoFit.Verdict.Incompatible);
        }

        static void CheckBlocked(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var quote = Quote(declared, true, Empty, 10, 0, 0, 0, 0);
            Assert.AreEqual(expected, quote.Fit);
            Assert.IsNull(quote.Result);
        }

        [Test]
        public void RoundsOnceAndPreservesLoss()
        {
            Assert.AreEqual(0L, Quote(Pallets, true, Empty, 0, 0, 0, 499, 1).Result.FuelGr);
            Assert.AreEqual(1L, Quote(Pallets, true, Empty, 0, 0, 0, 500, 1).Result.FuelGr);
            Assert.AreEqual(2L, Quote(Pallets, true, Empty, 0, 0, 0, 1501, 1).Result.FuelGr);
            Assert.AreEqual(-500L, Quote(Pallets, true, Empty, 100, 0, 0, 1000, 600).Result.NetGr);
        }

        [Test]
        public void RejectsMalformedConfirmations()
        {
            Assert.Throws<ArgumentNullException>(() => Quote(Pallets, true, null, 0, 0, 0, 0, 0));
            foreach (string id in new[] { null, "", " ", " a", "a " })
                Assert.Throws<ArgumentException>(() => Quote(Pallets, true, new[] { (id, D) }, 0, 0, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => Quote(Pallets, true, new[] { ("x", (Operation)9) }, 0, 0, 0, 0, 0));
        }

        [Test]
        public void RejectsNegativeInputs()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, true, Empty, -1, 0, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, true, Empty, 0, -1, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, true, Empty, 0, 0, -1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, true, Empty, 0, 0, 0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Quote(Pallets, true, Empty, 0, 0, 0, 0, -1));
        }

        [Test]
        public void ChecksMoneyOverflowAfterUnitConversion()
        {
            const long max = long.MaxValue;
            var pair = new[] { ("a", D), ("b", D) };
            Assert.AreEqual(max, Quote(Pallets, true, Empty, 0, 0, 0, max, 1000).Result.FuelGr);
            Assert.Throws<OverflowException>(() => Quote(Pallets, true, Empty, 0, 0, 0, max, 1001));
            Assert.Throws<OverflowException>(() => Quote(Pallets, true, pair, max, 1, 0, 0, 0));
            Assert.Throws<OverflowException>(() => Quote(Pallets, true, pair, 0, max, 0, 0, 0));
        }
    }
}
