using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BookReturns;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic copy counts and identifiers.
    public class B6414Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly History Stock = new History("K", "E", 20, 7, 3);

        [Test]
        public void PartialThenExhaustedInInputOrder()
        {
            var claims = new[] { new Claim("z", 6), new Claim("A", 7), new Claim("a", 2) };
            var original = (Claim[])claims.Clone();
            var first = Evaluate(Stock, claims, Pallets | CargoFit.Feature.LooseBulk);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(10L, first.Outcome.Initial);
            Assert.AreEqual(0L, first.Outcome.Remaining);
            Assert.AreEqual(3, first.Outcome.Decisions.Count);
            Assert.AreEqual(("z", 6L, 0L), first.Outcome.Decisions[0]);
            Assert.AreEqual(("A", 4L, 3L), first.Outcome.Decisions[1]);
            Assert.AreEqual(("a", 0L, 2L), first.Outcome.Decisions[2]);
            var repeat = Evaluate(Stock, claims, Pallets | CargoFit.Feature.LooseBulk);
            CollectionAssert.AreEqual(first.Outcome.Decisions, repeat.Outcome.Decisions);
            CollectionAssert.AreEqual(original, claims);
        }

        [Test]
        public void EmptyBatchPreservesBalance()
        {
            var result = Evaluate(Stock, Array.Empty<Claim>(), Pallets).Outcome;
            Assert.AreEqual(10L, result.Remaining);
            Assert.AreEqual(0, result.Decisions.Count);
        }

        [Test]
        public void ZeroPoolIsValid()
        {
            var result = Evaluate(new History("K", "E", 5, 3, 2),
                new[] { new Claim("x", 1) }, Pallets).Outcome;
            Assert.AreEqual(0L, result.Initial);
            Assert.AreEqual(("x", 0L, 1L), result.Decisions[0]);
        }

        [Test]
        public void ExactLimitAndLargeClaims()
        {
            var result = Evaluate(new History("K", "E", long.MaxValue, 0, 0),
                new[] { new Claim("x", long.MaxValue), new Claim("y", long.MaxValue) }, Pallets).Outcome;
            Assert.AreEqual(("x", long.MaxValue, 0L), result.Decisions[0]);
            Assert.AreEqual(("y", 0L, long.MaxValue), result.Decisions[1]);
        }

        [TestCase(3L, 4L, 0L)]
        [TestCase(3L, 2L, 2L)]
        [TestCase(long.MaxValue, long.MaxValue, 1L)]
        public void Contradiction(long received, long sold, long credited)
        {
            Assert.Throws<ArgumentException>(() =>
                Evaluate(new History("K", "E", received, sold, credited), Array.Empty<Claim>(), Pallets));
        }

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, -1)]
        public void NegativeHistory(int received, int sold, int credited)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Evaluate(new History("K", "E", received, sold, credited), Array.Empty<Claim>(), Pallets));
        }

        [Test]
        public void InvalidIdentifiersAndBatch()
        {
            Assert.Throws<ArgumentNullException>(() => Evaluate(Stock, null, Pallets));
            Assert.Throws<ArgumentException>(() =>
                Evaluate(new History(null, "E", 0, 0, 0), Array.Empty<Claim>(), Pallets));
            Assert.Throws<ArgumentException>(() =>
                Evaluate(new History("K", " ", 0, 0, 0), Array.Empty<Claim>(), Pallets));
            Assert.Throws<ArgumentException>(() => Evaluate(Stock, new[] { new Claim("", 1) }, Pallets));
            Assert.Throws<ArgumentException>(() =>
                Evaluate(Stock, new[] { new Claim("x", 10), new Claim("x", 1) }, Pallets));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void InvalidQuantity(int count)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                Evaluate(Stock, new[] { new Claim("x", count) }, Pallets));
        }

        [Test]
        public void CargoGate()
        {
            var claims = new[] { new Claim("x", 1) };
            foreach (var feature in new CargoFit.Feature?[] { null, (CargoFit.Feature)8 })
            {
                var unknown = Evaluate(Stock, claims, feature);
                Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
                Assert.IsNull(unknown.Outcome);
            }
            var incompatible = Evaluate(Stock, claims, CargoFit.Feature.None);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Outcome);
        }
    }
}
