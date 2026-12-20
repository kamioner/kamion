using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuppetCrossbarPairs;
using static Game.Gameplay.PuppetCrossbarPairs.Kind;
using static Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional stock for the puppet festival.
    public class B11002Tests
    {
        [Test]
        public void SplitsLotsInOrdinalOrderAndKeepsBothKindsOfSurplus()
        {
            var stock = new[]
            {
                new Lot("b", Crossbar, "X", 800, 3),
                new Lot("z", LineSet, "X", 800, 2),
                new Lot("B", Crossbar, "X", 800, 2),
                new Lot("L", LineSet, "X", 800, 1),
                new Lot("a", LineSet, "X", 801, 1)
            };
            var original = (Lot[])stock.Clone();
            var first = Match(Pallets, stock);
            Assert.That(first.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(first.Value.PairCount, Is.EqualTo(3L));
            Assert.That(first.Value.Pairs, Is.EqualTo(new[] { ("B", "L", 1), ("B", "z", 1), ("b", "z", 1) }));
            Assert.That(first.Value.Leftovers, Is.EqualTo(new[]
            {
                stock[4], new Lot("b", Crossbar, "X", 800, 2)
            }));
            Assert.That(stock, Is.EqualTo(original));
            Array.Reverse(stock);
            var repeat = Match(Pallets, stock).Value;
            Assert.That(repeat.Pairs, Is.EqualTo(first.Value.Pairs));
            Assert.That(repeat.Leftovers, Is.EqualTo(first.Value.Leftovers));
        }

        [Test]
        public void SameLengthButDifferentControlsLeaveBothLots()
        {
            var stock = new[] { new Lot("B", Crossbar, "X", 800, 1), new Lot("L", LineSet, "Y", 800, 1) };
            var result = Match(Pallets, stock).Value;
            Assert.That(result.PairCount, Is.Zero);
            Assert.That(result.Pairs, Is.Empty);
            Assert.That(result.Leftovers, Is.EqualTo(stock));
        }

        [Test]
        public void GatePrecedesInventoryValidation()
        {
            var unknown = Match(null, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Value, Is.Null);
            var blocked = Match(None, null);
            Assert.That(blocked.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(blocked.Value, Is.Null);
        }

        [Test]
        public void RejectsMalformedInventory()
        {
            var bar = new Lot("B", Crossbar, "X", 800, 1);
            Assert.Throws<ArgumentNullException>(() => Match(Pallets, null));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { bar, bar }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Lot(" ", LineSet, "X", 800, 1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Lot("L", LineSet, null, 800, 1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Lot("L", (Kind)9, "X", 800, 1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Lot("L", LineSet, "X", 0, 1) }));
            Assert.Throws<ArgumentException>(() => Match(Pallets, new[] { new Lot("L", LineSet, "X", 800, -1) }));
        }

        [Test]
        public void TotalsExceedIntRangeAcrossIndependentGroups()
        {
            var result = Match(Pallets, new[]
            {
                new Lot("A", Crossbar, "X", 800, int.MaxValue),
                new Lot("B", Crossbar, "Y", 800, 1),
                new Lot("C", LineSet, "Y", 800, 1),
                new Lot("D", LineSet, "X", 800, int.MaxValue)
            }).Value;
            Assert.That(result.PairCount, Is.EqualTo(2147483648L));
            Assert.That(result.Leftovers, Is.Empty);
            Assert.That(result.Pairs, Is.EqualTo(new[] { ("A", "D", int.MaxValue), ("B", "C", 1) }));
        }
    }
}
