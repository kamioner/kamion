using NUnit.Framework;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.PotatoPressDiversion;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic rejected lots, prices and travel costs.
    public sealed class B3905Tests
    {
        static Press Offer(string id, long price = 3, long cost = 0, long kg = 10,
            bool open = true) => new Press(id, open, new[] { "v" }, kg, price, cost);

        static Result Select(params Press[] offers) => Choose(Feature.Pallets, "v", 10, offers);

        [Test]
        public void MaximizesNetWithoutChangingInputs()
        {
            var varieties = new[] { "z", "v" };
            var offers = new[] { Offer("B", 8, 70), new Press("A", true, varieties, 10, 4, 5) };
            var result = Choose(Feature.Pallets | Feature.LooseBulk, "v", 10, offers);
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("A", result.PressId);
            Assert.AreEqual(35L, result.NetGrosz);
            Assert.AreEqual("B", offers[0].Id);
            Assert.AreEqual("z", varieties[0]);
            Assert.AreEqual(10L, offers[1].CapacityKg);
        }

        [Test]
        public void RequiresOneOpenPressForWholeLotAndExactVariety()
        {
            var result = Select(Offer("closed", open: false), Offer("small", kg: 9),
                Offer("smaller", kg: 1), new Press("other", true, new[] { "V" }, 10, 3, 0));
            Assert.AreEqual(Outcome.NoRoute, result.Status);
            Assert.AreEqual(null, result.PressId);
            Assert.AreEqual(Outcome.NoRoute, Select().Status);
        }

        [Test]
        public void RejectsLossButKeepsBreakEven()
        {
            Assert.AreEqual(Outcome.NoRoute, Select(Offer("A", cost: 31), Offer("B", cost: 32)).Status);
            var result = Select(Offer("A", cost: 31), Offer("B", cost: 30));
            Assert.AreEqual(Outcome.Selected, result.Status);
            Assert.AreEqual("B", result.PressId);
            Assert.AreEqual(0L, result.NetGrosz);
        }

        [Test]
        public void OrdinalTieIsIndependentOfOrder()
        {
            var a = Offer("a");
            var z = Offer("Z", 4, 10);
            Assert.AreEqual("Z", Select(a, z).PressId);
            Assert.AreEqual("Z", Select(z, a).PressId);
        }

        [Test]
        public void UnknownSkipsValidation()
        {
            Assert.AreEqual(Outcome.Unknown, Choose(null, null, 0, null).Status);
            Assert.AreEqual(Outcome.Unknown, Choose((Feature)9, null, 0, null).Status);
        }

        [Test]
        public void IncompatibleSkipsValidationAndPricing()
        {
            Assert.AreEqual(Outcome.Incompatible, Choose(Feature.None, null, 0, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Choose(Feature.LooseBulk, "v", 10,
                new[] { Offer("A", long.MaxValue) }).Status);
        }

        [Test]
        public void InvalidLotOrMissingList()
        {
            var offers = new[] { Offer("A") };
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, " ", 10, offers).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, "v", 0, offers).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, "v", -1, offers).Status);
            Assert.AreEqual(Outcome.InvalidData, Choose(Feature.Pallets, "v", 10, null).Status);
        }

        [Test]
        public void InvalidDefinitionsEvenAfterValidOffer()
        {
            var first = Offer("A");
            Assert.AreEqual(Outcome.InvalidData, Select(first, Offer("A", open: false)).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(first, Offer("")).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(first, Offer("B", kg: -1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(first, Offer("B", price: -1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(first, Offer("B", cost: -1)).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(new Press("B", true, null, 10, 1, 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(new Press("B", true, new[] { "v", "v" }, 10, 1, 0)).Status);
            Assert.AreEqual(Outcome.InvalidData, Select(new Press("B", true, new[] { " " }, 10, 1, 0)).Status);
        }

        [Test]
        public void ChecksRevenueBeforeSubtractingCost()
        {
            var max = Offer("A", long.MaxValue / 10);
            Assert.AreEqual(long.MaxValue - 7, Select(max).NetGrosz);
            Assert.AreEqual(Outcome.InvalidData, Select(max, Offer("B", long.MaxValue / 10 + 1, 10)).Status);
        }
    }
}
