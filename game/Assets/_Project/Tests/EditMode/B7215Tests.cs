using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.VeloPartsRush;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic offers, prices and continuous simulation minutes.
    public class B7215Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(101, 1440, 101, 1, true)]
        [TestCase(100, 1440, 100, 0, false)]
        [TestCase(99, 1440, 99, -1, false)]
        [TestCase(101, 1441, 0, -100, false)]
        public void DeadlineAndBreakEven(int bonus, int arrival, int earned, int net, bool recommended)
        {
            var run = Evaluate(Pallets, 600, new[] { new Offer("A", bonus, 125, 25, arrival, 1440) });
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            Assert.AreEqual(1, run.Results.Count);
            var result = run.Results[0];
            Assert.AreEqual(arrival <= 1440, result.OnTime);
            Assert.AreEqual(earned, result.EarnedBonusGr);
            Assert.AreEqual(75L, result.FuelGr);
            Assert.AreEqual(net, result.NetGr);
            Assert.AreEqual(recommended, result.Recommended);
        }

        [TestCase(499, 0)]
        [TestCase(500, 1)]
        [TestCase(501, 1)]
        [TestCase(2500, 3)]
        public void RoundOnce(int ml, int expected)
        {
            var offer = new Offer("A", 5, ml, 0, 0, 1);
            Assert.AreEqual(expected, Evaluate(Pallets, 1, new[] { offer }).Results[0].FuelGr);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void CargoFirst(int flags, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = flags < 0 ? (CargoFit.Feature?)null : (CargoFit.Feature)flags;
            var run = Evaluate(declared, -1, null);
            Assert.AreEqual(expected, run.Status);
            Assert.AreEqual(0, run.Results.Count);
        }

        [TestCase(null)]
        [TestCase(" ")]
        [TestCase(" A")]
        [TestCase("A")]
        public void InvalidOrDuplicateId(string id)
        {
            var offers = new[] { new Offer("A", 1, 0, 0, 0, 0), new Offer(id, 2, 0, 0, 0, 0) };
            Assert.Throws<ArgumentException>(() => Evaluate(Pallets, 1, offers));
        }

        [TestCase(-1, 0, 0, 0, 0, 1)]
        [TestCase(0, -1, 0, 0, 0, 1)]
        [TestCase(0, 0, -1, 0, 0, 1)]
        [TestCase(0, 0, 0, -1, 0, 1)]
        [TestCase(0, 0, 0, 0, -1, 1)]
        [TestCase(0, 0, 0, 0, 0, 0)]
        public void InvalidRange(int bonus, int ml, int tolls, int arrival, int deadline, int price)
        {
            var offer = new Offer("A", bonus, ml, tolls, arrival, deadline);
            Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(Pallets, price, new[] { offer }));
        }

        [Test]
        public void MissingOffers()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Pallets, 1, null));
        }

        [Test]
        public void CostLimits()
        {
            var offers = new[] { new Offer("A", 0, long.MaxValue, 0, 0, 0) };
            Assert.AreEqual(-long.MaxValue, Evaluate(Pallets, 1000, offers).Results[0].NetGr);
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, 1001, offers));
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, long.MaxValue, offers));
            var toll = new Offer("B", 0, 1, long.MaxValue, 0, 0);
            Assert.Throws<OverflowException>(() => Evaluate(Pallets, 1000, new[] { toll }));
        }

        [Test]
        public void StableOrderAndOrdinalIds()
        {
            var first = new Offer("a", 10, 0, 0, 1, 2);
            var second = new Offer("A", 20, 0, 0, 1, 2);
            var offers = new[] { first, second };
            var one = Evaluate(Pallets, 600, offers).Results;
            var two = Evaluate(Pallets, 600, offers).Results;
            Assert.AreEqual(first, offers[0]);
            Assert.AreEqual(second, offers[1]);
            Assert.AreEqual("a", one[0].Id);
            Assert.AreEqual("A", one[1].Id);
            Assert.AreEqual(one[0], two[0]);
            Assert.AreEqual(one[1], two[1]);
        }
    }
}
