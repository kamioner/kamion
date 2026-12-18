using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CandleRefill;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic course data.
    public class B4812Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void DeliveriesPrecedeSalesAndExactDepletionIsNotLoss()
        {
            var stands = new[] { new Stand("A", 2) };
            var events = new[]
            {
                new Movement("A", 1441, Kind.Sale, 5),
                new Movement("A", 1439, Kind.Sale, 2),
                new Movement("A", 1441, Kind.Delivery, 3),
                new Movement("A", 1441, Kind.Delivery, 2)
            };
            var original = (Movement[])events.Clone();
            var result = Rank(Pallets | CargoFit.Feature.Refrigeration, stands, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(0L, result.Ranking[0].RemainingUnits);
            Assert.AreEqual(0L, result.Ranking[0].LostUnits);
            Assert.IsNull(result.Ranking[0].FirstLossMinute);
            CollectionAssert.AreEqual(original, events);
            Assert.AreEqual(2L, stands[0].InitialUnits);
        }

        [Test]
        public void LostDemandDoesNotConsumeLaterDelivery()
        {
            var row = Rank(Pallets, new[] { new Stand("K", 2) }, new[]
            {
                new Movement("K", 4, Kind.Delivery, 6),
                new Movement("K", 0, Kind.Sale, 5),
                new Movement("K", 2, Kind.Sale, 2),
                new Movement("K", 5, Kind.Sale, 1)
            }).Ranking[0];
            Assert.AreEqual(0L, row.FirstLossMinute);
            Assert.AreEqual(5L, row.LostUnits);
            Assert.AreEqual(5L, row.RemainingUnits);
        }

        [Test]
        public void RankByTimeThenOrdinalWithUnaffectedStandsLast()
        {
            var rows = Rank(Pallets, new[]
            {
                new Stand("a", 0), new Stand("A", 1), new Stand("Z", 0),
                new Stand("B", 0), new Stand("C", 0)
            }, new[]
            {
                new Movement("a", 6, Kind.Sale, 9),
                new Movement("Z", 6, Kind.Sale, 1),
                new Movement("C", 5, Kind.Sale, 1),
                new Movement("B", long.MaxValue, Kind.Sale, 1)
            }).Ranking;
            Assert.AreEqual(5, rows.Count);
            Assert.AreEqual("C", rows[0].Id);
            Assert.AreEqual("Z", rows[1].Id);
            Assert.AreEqual("a", rows[2].Id);
            Assert.AreEqual("B", rows[3].Id);
            Assert.AreEqual("A", rows[4].Id);
            Assert.AreEqual(1L, rows[4].RemainingUnits);
        }

        [Test]
        public void EmptyCourseHasEmptyRanking()
        {
            Assert.AreEqual(0, Rank(Pallets, Array.Empty<Stand>(), Array.Empty<Movement>()).Ranking.Count);
        }

        [Test]
        public void CargoGateSkipsCalculation()
        {
            var unknown = Rank(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Ranking);
            var rejected = Rank(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, rejected.Status);
            Assert.IsNull(rejected.Ranking);
        }

        [Test]
        public void RejectMalformedDefinitions()
        {
            var empty = Array.Empty<Movement>();
            var stand = new Stand("A", 0);
            Assert.Throws<ArgumentNullException>(() => Rank(Pallets, null, empty));
            Assert.Throws<ArgumentNullException>(() => Rank(Pallets, new[] { stand }, null));
            Assert.Throws<ArgumentException>(() => Rank(Pallets, new[] { stand, stand }, empty));
            Assert.Throws<ArgumentException>(() => Rank(Pallets, new[] { new Stand(" ", 0) }, empty));
            Assert.Throws<ArgumentException>(() => Rank(Pallets, new[] { new Stand("A", -1) }, empty));
        }

        [Test]
        public void RejectMalformedMovements()
        {
            var stands = new[] { new Stand("A", 0) };
            void Apply(Movement m) => Rank(Pallets, stands, new[] { m });
            Assert.Throws<ArgumentException>(() => Apply(new Movement("a", 0, Kind.Sale, 1)));
            Assert.Throws<ArgumentException>(() => Apply(new Movement("", 0, Kind.Sale, 1)));
            Assert.Throws<ArgumentException>(() => Apply(new Movement("A", -1, Kind.Sale, 1)));
            Assert.Throws<ArgumentException>(() => Apply(new Movement("A", 0, Kind.Delivery, 0)));
            Assert.Throws<ArgumentException>(() => Apply(new Movement("A", 0, Kind.Sale, -1)));
            Assert.Throws<ArgumentException>(() => Apply(new Movement("A", 0, (Kind)99, 1)));
        }

        [Test]
        public void RejectStockAndLossOverflow()
        {
            Assert.Throws<OverflowException>(() => Rank(Pallets, new[] { new Stand("A", long.MaxValue) },
                new[] { new Movement("A", 0, Kind.Delivery, 1) }));
            Assert.Throws<OverflowException>(() => Rank(Pallets, new[] { new Stand("A", 0) },
                new[] { new Movement("A", 0, Kind.Sale, long.MaxValue), new Movement("A", 1, Kind.Sale, 1) }));
        }
    }
}
