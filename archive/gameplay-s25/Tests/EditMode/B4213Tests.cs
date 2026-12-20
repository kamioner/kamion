using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiaryFreight;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic masses and prices.
    public class B4213Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(1000, "floor", 120)]
        [TestCase(1001, "rate", 150)]
        public void StartedKgChangesWinner(int grams, string id, int net)
        {
            var offers = new[]
            {
                new Offer("rate", 1000, 1001, 0, 80, 10),
                new Offer("floor", 1000, 1001, 200, 1, 80),
                new Offer("short", 0, 999, 999, 0, 0),
                new Offer("heavy", 1002, 2000, 999, 0, 0)
            };
            var result = Select(Pallets | CargoFit.Feature.Refrigeration, grams, offers);
            Assert.AreEqual(Status.Selected, result.State);
            Assert.AreEqual(id, result.OfferId);
            Assert.AreEqual((long)net, result.NetGr);
            Assert.AreEqual("rate", offers[0].Id);
        }

        [Test]
        public void TieAtZeroIsOrdinalInBothOrders()
        {
            var a = new Offer("a", 0, 1, 1, 0, 1);
            var z = new Offer("Z", 0, 1, 0, 3, 0);
            Assert.AreEqual("Z", Select(Pallets, 0, new[] { a, z }).OfferId);
            Assert.AreEqual("Z", Select(Pallets, 0, new[] { z, a }).OfferId);
        }

        [Test]
        public void NoEligibleNonnegativeOffer()
        {
            Assert.AreEqual(Status.NoOffer, Select(Pallets, 1, new Offer[0]).State);
            var loss = new Offer("loss", 1, 1, 1, 2, 3);
            var outside = new Offer("out", 2, 3, 9, 0, 0);
            Assert.AreEqual(Status.NoOffer, Select(Pallets, 1, new[] { loss, outside }).State);
        }

        [Test]
        public void FitBeforeValidation()
        {
            Assert.AreEqual(Status.Unknown, Select(null, -1, null).State);
            Assert.AreEqual(Status.Unknown, Select((CargoFit.Feature)9, -1, null).State);
            Assert.AreEqual(Status.Incompatible, Select(CargoFit.Feature.None, -1, null).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 1, null).State);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, -1, new Offer[0]).State);
        }

        [Test]
        public void RejectBadDefinitionsEvenAfterWinner()
        {
            var valid = new Offer("A", 0, 1, 1, 0, 0);
            foreach (var bad in new[]
            {
                default(Offer), new Offer("", 0, 1, 0, 0, 0),
                new Offer(" ", 0, 1, 0, 0, 0), new Offer("A", 2, 3, 0, 0, 0),
                new Offer("B", -1, 1, 0, 0, 0), new Offer("B", 2, 1, 0, 0, 0),
                new Offer("B", 0, 1, -1, 0, 0), new Offer("B", 0, 1, 0, -1, 0),
                new Offer("B", 0, 1, 0, 0, -1)
            })
                Assert.AreEqual(Status.InvalidData, Select(Pallets, 1, new[] { valid, bad }).State);
        }

        [Test]
        public void LongLimits()
        {
            var high = new Offer("H", 0, long.MaxValue, 0, long.MaxValue, 0);
            var unit = new Offer("U", 0, long.MaxValue, 0, 1, 0);
            Assert.AreEqual(long.MaxValue, Select(Pallets, 1000, new[] { high }).NetGr);
            Assert.AreEqual(Status.InvalidData, Select(Pallets, 1001, new[] { unit, high }).State);
            Assert.AreEqual(9223372036854776L, Select(Pallets, long.MaxValue, new[] { unit }).NetGr);
        }
    }
}
