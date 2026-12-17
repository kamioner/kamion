using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.FerryDeck;
using static Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic vehicle and deck limits.
    public class B2204Tests
    {
        private static readonly Measurements Vehicle = new Measurements(4000, 2550, 38000);

        [Test]
        public void CargoGate()
        {
            var unknown = FerryDeck.Check(Pallets, null, Vehicle, null);
            Assert.AreEqual(Verdict.Unknown, unknown.Status);
            Assert.AreEqual(0, unknown.Decks.Count);
            var rejected = FerryDeck.Check(Pallets, None, Vehicle, null);
            Assert.AreEqual(Verdict.Incompatible, rejected.Status);
            Assert.AreEqual(0, rejected.Decks.Count);
            Assert.AreEqual(1, rejected.Missing.Count);
            Assert.AreEqual(Pallets, rejected.Missing[0]);
        }

        [Test]
        public void AllDecksInOrdinalOrder()
        {
            var result = FerryDeck.Check(Pallets, Pallets, Vehicle, new[]
            {
                new Deck("a", new Measurements(3900, 2600, 37500)),
                new Deck("Z", new Measurements(4000, null, 38000)),
                new Deck("A", Vehicle),
                new Deck("b", new Measurements(null, 2500, 39000))
            });
            Assert.AreEqual(Verdict.Compatible, result.Status);
            Assert.AreEqual(0, result.Missing.Count);
            Assert.AreEqual(4, result.Decks.Count);
            Verify(result.Decks[0], "A", Fit.Fits, 0, 0, 0);
            Verify(result.Decks[1], "Z", Fit.Unknown, 0, null, 0);
            Verify(result.Decks[2], "a", Fit.Exceeded, 100, 0, 500);
            Verify(result.Decks[3], "b", Fit.Exceeded, null, 50, 0);
        }

        [Test]
        public void ZeroMissingAndMaximum()
        {
            var result = FerryDeck.Check(Pallets, Pallets | Refrigeration,
                new Measurements(long.MaxValue, 0, null),
                new[] { new Deck("C", new Measurements(0, long.MaxValue, 0)) });
            Verify(result.Decks[0], "C", Fit.Exceeded, long.MaxValue, 0, null);
        }

        [Test]
        public void InvalidInputs()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Measurements(-1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Measurements(0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Measurements(0, 0, long.MinValue));
            var deck = new Deck("D", Vehicle);
            Assert.Throws<ArgumentException>(() => FerryDeck.Check(Pallets, Pallets, Vehicle, new[] { deck, deck }));
            Assert.Throws<ArgumentException>(() => FerryDeck.Check(Pallets, Pallets, Vehicle, new[] { default(Deck) }));
            Assert.Throws<ArgumentNullException>(() => FerryDeck.Check(Pallets, Pallets, Vehicle, null));
        }

        private static void Verify(Assessment deck, string id, Fit status, long? height, long? width, long? mass)
        {
            Assert.AreEqual(id, deck.Id);
            Assert.AreEqual(status, deck.Status);
            Assert.AreEqual(height, deck.Excess.HeightMm);
            Assert.AreEqual(width, deck.Excess.WidthMm);
            Assert.AreEqual(mass, deck.Excess.MassKg);
        }
    }
}
