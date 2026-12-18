using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessRelay;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic simulation minutes and prices in grosz.
    public class B5209Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CheapestOnTimeCrossesMidnightAndIncludesSetup()
        {
            var offers = new[]
            {
                new Offer("late", 1, 2, 3, 10, 6),
                new Offer("early", 501, 2, 3, 9, 5),
                new Offer("exact", 500, 2, 3, 10, 5)
            };
            var evaluation = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 1430, 1450, offers);
            Assert.AreEqual(CargoFit.Verdict.Compatible, evaluation.Status);
            var plan = evaluation.Result;
            Assert.AreEqual(3, plan.Schedules.Count);
            Assert.AreEqual("late", plan.Schedules[0].Offer.Id);
            Assert.AreEqual(1, plan.Schedules[0].LateMinutes);
            Assert.AreEqual(1449, plan.Schedules[1].ReadyAt);
            Assert.AreEqual(0, plan.Schedules[1].LateMinutes);
            var winner = plan.Selected.Value;
            Assert.AreEqual("exact", winner.Offer.Id);
            Assert.AreEqual(500, winner.Offer.PriceGrosz);
            Assert.AreEqual(1432, winner.FoldedAt);
            Assert.AreEqual(1435, winner.LoadedAt);
            Assert.AreEqual(1445, winner.ArrivedAt);
            Assert.AreEqual(1450, winner.ReadyAt);
            Assert.AreEqual(20, winner.DurationMinutes);
            Assert.AreEqual(0, winner.LateMinutes);
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputIntact()
        {
            var a = new Offer("a", long.MaxValue, 0, 0, 0, 0);
            var z = new Offer("Z", long.MaxValue, 0, 0, 0, 1);
            var offers = new[] { a, z };
            var first = Evaluate(Pallets, 0, 1, offers).Result;
            var second = Evaluate(Pallets, 0, 1, offers).Result;
            Assert.AreEqual("Z", first.Selected.Value.Offer.Id);
            Assert.AreEqual(first.Selected, second.Selected);
            CollectionAssert.AreEqual(first.Schedules, second.Schedules);
            CollectionAssert.AreEqual(new[] { a, z }, offers);
            Assert.AreEqual("Z", Evaluate(Pallets, 0, 1, new[] { z, a }).Result.Selected.Value.Offer.Id);
        }

        [Test]
        public void ZeroDurationAtLastMinuteIsAllowed()
        {
            var offer = new Offer("free", 0, 0, 0, 0, 0);
            var plan = Evaluate(Pallets, long.MaxValue, long.MaxValue, new[] { offer }).Result;
            Assert.AreEqual(long.MaxValue, plan.Selected.Value.ReadyAt);
        }

        [Test]
        public void UnreachableDeadlineRetainsEveryDelay()
        {
            var plan = Evaluate(Pallets, 9, 7, new[]
            {
                new Offer("B", 2, 0, 0, 5, 0),
                new Offer("A", 1, 0, 0, 0, 0)
            }).Result;
            Assert.IsNull(plan.Selected);
            Assert.AreEqual(7, plan.Schedules[0].LateMinutes);
            Assert.AreEqual(2, plan.Schedules[1].LateMinutes);
        }

        [Test]
        public void NoOffersIsInfeasible()
        {
            var plan = Evaluate(Pallets, 0, 10, Array.Empty<Offer>()).Result;
            Assert.IsNull(plan.Selected);
            Assert.IsEmpty(plan.Schedules);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        public void GatePrecedesValidation(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var evaluation = Evaluate(declared, -1, -1, null);
            Assert.AreEqual(expected, evaluation.Status);
            Assert.IsNull(evaluation.Result);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("A")]
        public void MissingOrRepeatedIdAfterValidOffer(string id)
        {
            var offers = new[] { new Offer("A", 1, 0, 0, 0, 0), new Offer(id, 2, 1, 2, 3, 4) };
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 0, 0, offers));
        }

        [Test]
        public void MissingListIsInvalid()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 0, 0, null));
        }

        [TestCase(-1, 0, 0, 0, 0, 0, 0)]
        [TestCase(0, -1, 0, 0, 0, 0, 0)]
        [TestCase(0, 0, -1, 0, 0, 0, 0)]
        [TestCase(0, 0, 0, -1, 0, 0, 0)]
        [TestCase(0, 0, 0, 0, -1, 0, 0)]
        [TestCase(0, 0, 0, 0, 0, -1, 0)]
        [TestCase(0, 0, 0, 0, 0, 0, -1)]
        public void RejectsNegativeValues(int end, int start, int price, int fold, int load, int drive, int setup)
        {
            var offers = new[] { new Offer("A", price, fold, load, drive, setup) };
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, end, start, offers));
        }

        [TestCase(1, 0, 0, 0)]
        [TestCase(0, 1, 0, 0)]
        [TestCase(0, 0, 1, 0)]
        [TestCase(0, 0, 0, 1)]
        public void RejectsOverflowAtEachStage(int fold, int load, int drive, int setup)
        {
            var offers = new[] { new Offer("A", 0, fold, load, drive, setup) };
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, long.MaxValue, long.MaxValue, offers));
        }
    }
}
