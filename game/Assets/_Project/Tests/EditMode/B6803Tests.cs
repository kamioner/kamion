using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using Lot = Game.Gameplay.BerryMix.Lot;
using State = Game.Gameplay.BerryMix.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional offers, capacities and prices.
    public class B6803Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void TwoCheaperLotsWinAtBothLimitsWithoutChangingInput()
        {
            var a = new Lot("A", 900000, 2, 9000);
            var b = new Lot("B", 600000, 1, 6000);
            var c = new Lot("C", 400000, 1, 5000);
            var offers = new[] { c, a, b };
            var result = BerryMix.Choose(Both, 1000000, 2, offers);
            Assert.AreEqual(State.Selected, result.State);
            Assert.IsEmpty(result.Missing);
            Assert.AreEqual(new[] { "B", "C" }, result.Plan.Ids);
            Assert.AreEqual(11000, result.Plan.FreightGrosze);
            Assert.AreEqual(1000000, result.Plan.GrossGrams);
            Assert.AreEqual(2, result.Plan.Places);
            Assert.AreEqual(new[] { c, a, b }, offers);
            Assert.AreEqual(result.Plan.Ids, BerryMix.Choose(Both, 1000000, 2, offers).Plan.Ids);
            Assert.AreEqual(new[] { "A" }, BerryMix.Choose(Both, 999999, 2, offers).Plan.Ids);
            Assert.AreEqual(new[] { "B" }, BerryMix.Choose(Both, 1000000, 1, offers).Plan.Ids);
        }

        [Test]
        public void LowerWeightThenOrdinalIdsRegardlessOfOrder()
        {
            var heavy = new Lot("A", 5, 2, 10);
            var first = new Lot("B", 2, 1, 5);
            var upper = new Lot("Z", 2, 1, 5);
            var lower = new Lot("a", 2, 1, 5);
            foreach (var lots in new[] { new[] { heavy, lower, upper, first }, new[] { first, upper, lower, heavy } })
                Assert.AreEqual(new[] { "B", "Z" }, BerryMix.Choose(Both, 5, 2, lots).Plan.Ids);
        }

        [Test]
        public void FitBeforeValidation()
        {
            CheckFit(null, State.Unknown);
            CheckFit((Feature)8, State.Unknown);
            CheckFit(Feature.Pallets, State.Incompatible, Feature.Refrigeration);
            CheckFit(Feature.Refrigeration, State.Incompatible, Feature.Pallets);
            CheckFit(Feature.None, State.Incompatible, Feature.Pallets, Feature.Refrigeration);
        }

        static void CheckFit(Feature? declared, State state, params Feature[] missing)
        {
            var result = BerryMix.Choose(declared, -1, -1, null);
            Assert.AreEqual(state, result.State);
            Assert.AreEqual(missing, result.Missing);
            Assert.IsNull(result.Plan);
        }

        [TestCase(null, 1, 1, 1)]
        [TestCase(" ", 1, 1, 1)]
        [TestCase(" A", 1, 1, 1)]
        [TestCase("A", 0, 1, 1)]
        [TestCase("A", 1, 0, 1)]
        [TestCase("A", 1, 1, -1)]
        public void InvalidLot(string id, int grams, int places, int freight)
        {
            Reject(State.InvalidData, 1, 1, new Lot(id, grams, places, freight));
        }

        static void Reject(State state, long grams, int places, params Lot[] offers)
        {
            var result = BerryMix.Choose(Both, grams, places, offers);
            Assert.AreEqual(state, result.State);
            Assert.IsNull(result.Plan);
        }

        [Test]
        public void InvalidVersusInfeasible()
        {
            var lot = new Lot("A", 2, 2, 0);
            Reject(State.InvalidData, 1, 1, null);
            Reject(State.InvalidData, 1, 1, lot, lot);
            Reject(State.InvalidData, -1, 2, lot);
            Reject(State.InvalidData, 2, -1, lot);
            Reject(State.Infeasible, 2, 2);
            Reject(State.Infeasible, 1, 2, lot);
            Reject(State.Infeasible, 2, 1, lot);
            Reject(State.Infeasible, 0, 0, lot);
            Assert.AreEqual(new[] { "A" }, BerryMix.Choose(Both, 2, 2, new[] { lot }).Plan.Ids);
        }

        [Test]
        public void OnlyFeasibleFreightOverflowInvalidatesOptimum()
        {
            var extra = new Lot("B", 1, 1, 1);
            Reject(State.InvalidData, 2, 2, new Lot("A", 1, 1, long.MaxValue), extra);
            var full = new Lot("A", long.MaxValue, int.MaxValue, long.MaxValue);
            var result = BerryMix.Choose(Both, long.MaxValue, int.MaxValue, new[] { extra, full });
            Assert.AreEqual(long.MaxValue, result.Plan.FreightGrosze);
            Assert.AreEqual(new[] { "A" }, result.Plan.Ids);
        }
    }
}
