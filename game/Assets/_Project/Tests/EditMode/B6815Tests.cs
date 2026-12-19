using System;
using NUnit.Framework;
using static Game.Gameplay.BerryStatement;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic postings, times in minutes and money in grosze.
    public class B6815Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        static Posting Pay(string id, long minute = 0, long amount = 100, string trip = "a")
            => new Posting(id, "F", trip, minute, Kind.Freight, amount);

        [Test]
        public void MidnightSplitsTripAndReplayDoesNotPayTwice()
        {
            var payment = Pay("p", 1440);
            var events = new[] {
                new Posting("c", "F", "a", 1439, Kind.Refrigeration, 7),
                payment, payment, Pay("P", 2879, 50, "Z"),
                new Posting("d", "F", "a", 1500, Kind.Refrigeration, 12),
                new Posting("x", "f", "a", 1440, Kind.Freight, 900),
                Pay("next", 2880)
            };
            var copy = (Posting[])events.Clone();
            var first = Build("F", 0, Both, events).Result;
            Assert.AreEqual(-7L, first.Total.BalanceGrosze);
            var day = Build("F", 1440, Both, events);
            Assert.AreEqual(Verdict.Compatible, day.Status);
            Assert.IsEmpty(day.Missing);
            Assert.AreEqual(2, day.Result.Trips.Count);
            Assert.AreEqual("Z", day.Result.Trips[0].TripId);
            Check(day.Result.Trips[0].Sum, 50, 0, 50);
            Assert.AreEqual("a", day.Result.Trips[1].TripId);
            Check(day.Result.Trips[1].Sum, 100, 12, 88);
            Check(day.Result.Total, 150, 12, 138);
            CollectionAssert.AreEqual(copy, events);
            Array.Reverse(copy);
            var again = Build("F", 1440, Both, copy).Result;
            CollectionAssert.AreEqual(day.Result.Trips, again.Trips);
            Assert.AreEqual(day.Result.Total, again.Total);
        }

        static void Check(Amounts sum, long freight, long cost, long balance)
        {
            Assert.AreEqual(freight, sum.FreightGrosze);
            Assert.AreEqual(cost, sum.RefrigerationGrosze);
            Assert.AreEqual(balance, sum.BalanceGrosze);
        }

        [Test]
        public void EmptyDay()
        {
            var report = Build("F", 0, Both, new[] { Pay("p", 1440) }).Result;
            Assert.IsEmpty(report.Trips);
            Check(report.Total, 0, 0, 0);
        }

        [Test]
        public void ConflictBeforeFiltering()
        {
            Assert.Throws<ArgumentException>(() => Build("F", 0, Both, new[] { Pay("p"), Pay("p", 1440) }));
            Assert.Throws<ArgumentException>(() => Build("F", 0, Both, new[] { Pay("p", 1440), Pay("p", 1440, 1) }));
        }

        [Test]
        public void InvalidInput()
        {
            Assert.Throws<ArgumentNullException>(() => Build("F", 0, Both, null));
            Assert.Throws<ArgumentException>(() => Build(" ", 0, Both, Array.Empty<Posting>()));
            Assert.Throws<ArgumentException>(() => Build("F", 0, Both, new[] { Pay("") }));
            Assert.Throws<ArgumentException>(() => Build("F", 0, Both, new[] { Pay("p", trip: null) }));
            Assert.Throws<ArgumentException>(() => Build("F", 0, Both, new[] { new Posting("p", " ", "a", 0, Kind.Freight, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build("F", 1, Both, Array.Empty<Posting>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build("F", -1440, Both, Array.Empty<Posting>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build("F", 0, Both, new[] { Pay("p", -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build("F", 0, Both, new[] { Pay("p", 0, -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Build("F", 0, Both, new[] { new Posting("p", "F", "a", 0, (Kind)7, 1) }));
        }

        [Test]
        public void Overflow()
        {
            long last = long.MaxValue / 1440 * 1440;
            Assert.Throws<OverflowException>(() => Build("F", last, Both, Array.Empty<Posting>()));
            var max = Pay("m", 0, long.MaxValue);
            Assert.Throws<OverflowException>(() => Build("F", 0, Both, new[] { max, Pay("p") }));
            Assert.Throws<OverflowException>(() => Build("F", 0, Both, new[] { max, Pay("p", trip: "b") }));
        }

        [TestCase(Feature.Pallets, Feature.Refrigeration)]
        [TestCase(Feature.Refrigeration, Feature.Pallets)]
        public void MissingFeature(Feature declared, Feature missing)
        {
            var result = Build("F", 0, declared, new[] { Pay("p") });
            Assert.AreEqual(Verdict.Incompatible, result.Status);
            CollectionAssert.AreEqual(new[] { missing }, result.Missing);
            Assert.IsNull(result.Result);
        }

        [Test]
        public void UnknownSkipsArithmetic()
        {
            var result = Build("F", 0, null, new[] { Pay("m", 0, long.MaxValue), Pay("p") });
            Assert.AreEqual(Verdict.Unknown, result.Status);
            Assert.IsEmpty(result.Missing);
            Assert.IsNull(result.Result);
        }
    }
}
