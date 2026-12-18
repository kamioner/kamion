using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessSheets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample tournament data.
    public class B5204Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        private static Round R(string id, params (string, long)[] active) => new Round(id, active);

        [Test]
        public void PoolsRoundsBeforeRoundingAndKeepsLanguagesSeparate()
        {
            var languages = new[] { new Language("pl", 2, 10, 2), new Language("EN", 30, 5, 1) };
            var rounds = new[] { R("z", ("pl", 3), ("EN", 4)), R("a", ("pl", 3)) };
            var first = Plan(Pallets | CargoFit.Feature.Refrigeration, languages, rounds);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(2, first.Orders.Count);
            var en = first.Orders[0];
            var pl = first.Orders[1];
            Assert.AreEqual(("EN", 4L, 0L, 0L), (en.LanguageId, en.Required, en.Shortage, en.Reams));
            Assert.AreEqual(("pl", 12L, 10L, 1L), (pl.LanguageId, pl.Required, pl.Shortage, pl.Reams));
            CollectionAssert.AreEqual(first.Orders, Plan(Pallets, languages, rounds).Orders);
            Assert.AreEqual("pl", languages[0].Id);
            Assert.AreEqual("z", rounds[0].Id);
            Assert.AreEqual(("pl", 3L), rounds[0].Active[0]);
        }

        [TestCase(0L, 0L)]
        [TestCase(2L, 0L)]
        [TestCase(3L, 1L)]
        [TestCase(12L, 1L)]
        [TestCase(13L, 2L)]
        [TestCase(long.MaxValue, 922337203685477581L)]
        public void ReamBoundary(long players, long expected)
        {
            var plan = Plan(Pallets, new[] { new Language("x", 2, 10, 1) }, new[] { R("1", ("x", players)) });
            Assert.AreEqual(expected, plan.Orders[0].Reams);
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase((CargoFit.Feature)8, CargoFit.Verdict.Unknown)]
        [TestCase(CargoFit.Feature.None, CargoFit.Verdict.Incompatible)]
        [TestCase(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible)]
        public void ChecksVehicleBeforeData(CargoFit.Feature? declared, CargoFit.Verdict expected)
        {
            var plan = Plan(declared, null, null);
            Assert.AreEqual(expected, plan.Status);
            Assert.IsNull(plan.Orders);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var x = new Language("x", 0, 10, 1);
            var none = Array.Empty<Round>();
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, null, none));
            Assert.Throws<ArgumentNullException>(() => Plan(Pallets, new[] { x }, null));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { x, x }, none));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, new[] { new Language(" ", 0, 1, 1) }, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Language("x", -1, 1, 1) }, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Language("x", 0, 0, 1) }, none));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, new[] { new Language("x", 0, 1, 0) }, none));
        }

        [Test]
        public void RejectsInvalidRounds()
        {
            var languages = new[] { new Language("x", 0, 10, 1) };
            Assert.Throws<ArgumentException>(() => Plan(Pallets, languages, new[] { R(null) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, languages, new[] { R("a"), R("a") }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, languages, new[] { new Round("a", null) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, languages, new[] { R("a", ("X", 1)) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, languages, new[] { R("a", ("", 1)) }));
            Assert.Throws<ArgumentException>(() => Plan(Pallets, languages, new[] { R("a", ("x", 1), ("x", 1)) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Plan(Pallets, languages, new[] { R("a", ("x", -1)) }));
        }

        [Test]
        public void RejectsSumAndProductOverflow()
        {
            var max = R("a", ("x", long.MaxValue));
            Assert.Throws<OverflowException>(() => Plan(Pallets, new[] { new Language("x", 0, 1, 1) },
                new[] { max, R("b", ("x", 1)) }));
            Assert.Throws<OverflowException>(() => Plan(Pallets, new[] { new Language("x", 0, 1, 2) },
                new[] { max }));
        }
    }
}
