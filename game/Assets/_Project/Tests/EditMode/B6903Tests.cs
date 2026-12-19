using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FlaxOilFarms;

namespace Game.Tests.EditMode
{
    public class B6903Tests
    {
        // WORKING_VALUE: synthetic offers crossing midnight.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static Offer Farm(string id, long grams = 500, long meters = 20, int slots = 2,
            long arrival = 1435, long opens = 1440, long closes = 1450, long load = 10)
            => new Offer(id, slots, grams, meters, arrival, opens, closes, load);

        [Test]
        public void FiltersBeforeRankingAndWaitsUntilOpening()
        {
            var offers = new[] { Farm("full", 900, slots: 3), Farm("late", 800, arrival: 1441),
                Farm("wait", 700, load: 11), Farm("near", 499, 0), Farm("best") };
            var choice = Choose(Pallets, 2, offers);
            Assert.AreEqual(CargoFit.Verdict.Compatible, choice.Verdict);
            var pickup = choice.Result.Value;
            Assert.AreEqual("best", pickup.Offer.Id);
            Assert.AreEqual(5L, pickup.WaitingMinutes);
            Assert.AreEqual(1440L, pickup.Start);
            Assert.AreEqual(1450L, pickup.Finish);
        }

        [Test]
        public void DetourThenOrdinalRepeatablyWithoutReordering()
        {
            var offers = new[] { Farm("a"), Farm("A", meters: 21), Farm("Z") };
            Assert.AreEqual("Z", Choose(Pallets, 2, offers).Result.Value.Offer.Id);
            Assert.AreEqual("Z", Choose(Pallets, 2, offers).Result.Value.Offer.Id);
            Assert.AreEqual("a", offers[0].Id);
            Assert.AreEqual("A", offers[1].Id);
            Assert.AreEqual("Z", offers[2].Id);
            Array.Reverse(offers);
            Assert.AreEqual("Z", Choose(Pallets, 2, offers).Result.Value.Offer.Id);
        }

        [Test]
        public void EmptyOrInfeasible()
        {
            var empty = Choose(Pallets, 2, Array.Empty<Offer>());
            Assert.AreEqual(CargoFit.Verdict.Compatible, empty.Verdict);
            Assert.IsNull(empty.Result);
            Assert.IsNull(Choose(Pallets, 0, new[] { Farm("a") }).Result);
            Assert.IsNull(Choose(Pallets, 2, new[] { Farm("a", arrival: 1450) }).Result);
        }

        [Test]
        public void NoClockWraparound()
        {
            const long end = long.MaxValue;
            var offers = new[] { Farm("overflow", 600, arrival: end - 9, closes: end),
                Farm("ok", arrival: end - 10, closes: end) };
            var pickup = Choose(Pallets, 2, offers).Result.Value;
            Assert.AreEqual("ok", pickup.Offer.Id);
            Assert.AreEqual(0L, pickup.WaitingMinutes);
            Assert.AreEqual(end, pickup.Finish);
        }

        [Test]
        public void CargoGate()
        {
            var offers = new[] { Farm("a") };
            var unknown = Choose(null, 2, offers);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Result);
            var incompatible = Choose(CargoFit.Feature.LooseBulk, 2, offers);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Verdict);
            Assert.IsNull(incompatible.Result);
        }

        [Test]
        public void InvalidIncludingSkippedOffers()
        {
            Assert.Throws<ArgumentNullException>(() => Choose(Pallets, 2, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Pallets, -1, Array.Empty<Offer>()));
            foreach (var id in new[] { null, " ", " a", "a" })
                Assert.Throws<ArgumentException>(() => Choose(Pallets, 2,
                    new[] { Farm("a"), Farm(id, slots: 3) }));
            foreach (var bad in new[] { Farm("b", 0), Farm("b", meters: -1), Farm("b", slots: 0),
                Farm("b", arrival: -1), Farm("b", opens: -1), Farm("b", closes: 1440),
                Farm("b", load: 0) })
                Assert.Throws<ArgumentOutOfRangeException>(() => Choose(Pallets, 2,
                    new[] { Farm("a"), bad }));
        }
    }
}
