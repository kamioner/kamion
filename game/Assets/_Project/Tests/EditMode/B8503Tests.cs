using System;
using Game.Gameplay;
using NUnit.Framework;
using Insert = Game.Gameplay.RailExpoBridge.Insert;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE), lengths in mm.
    public class B8503Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void ExactPairBeatsLongerSingleAndCannotReuseStock()
        {
            var stock = new[] { new Insert("C", 9), new Insert("B", 5), new Insert("A", 5) };
            var fit = RailExpoBridge.Select(Pallets, 10, stock);
            Assert.That(fit.Status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(fit.Result.Ids, Is.EqualTo(new[] { "A", "B" }));
            Assert.That(fit.Result.MissingMm, Is.Zero);
            var partial = RailExpoBridge.Select(Pallets, 10, new[] { stock[1] });
            Assert.That(partial.Result.Ids, Is.EqualTo(new[] { "B" }));
            Assert.That(partial.Result.MissingMm, Is.EqualTo(5));
        }

        [Test]
        public void FewerPiecesWinBeforeIds()
        {
            var stock = new[] { new Insert("A", 4), new Insert("B", 6), new Insert("Z", 10) };
            var result = RailExpoBridge.Select(Pallets, 11, stock).Result;
            Assert.That(result.Ids, Is.EqualTo(new[] { "Z" }));
            Assert.That(result.MissingMm, Is.EqualTo(1));
        }

        [Test]
        public void OrdinalTieIsRepeatableAndLeavesInputUntouched()
        {
            var stock = new[] { new Insert("a", 6), new Insert("B", 4),
                new Insert("Z", 7), new Insert("A", 3) };
            var before = (Insert[])stock.Clone();
            var expected = new[] { "A", "Z" };
            Assert.That(RailExpoBridge.Select(Pallets, 10, stock).Result.Ids, Is.EqualTo(expected));
            Assert.That(RailExpoBridge.Select(Pallets, 10, stock).Result.Ids, Is.EqualTo(expected));
            Assert.That(stock, Is.EqualTo(before));
            Array.Reverse(stock);
            Assert.That(RailExpoBridge.Select(Pallets, 10, stock).Result.Ids, Is.EqualTo(expected));
        }

        [Test]
        public void EmptyAndOversizeStockLeaveGapOpen()
        {
            var empty = RailExpoBridge.Select(Pallets, 7, Array.Empty<Insert>()).Result;
            Assert.That(empty.Ids, Is.Empty);
            Assert.That(empty.MissingMm, Is.EqualTo(7));
            var zero = RailExpoBridge.Select(Pallets, 0, new[] { new Insert("A", 1) }).Result;
            Assert.That(zero.Ids, Is.Empty);
            Assert.That(zero.MissingMm, Is.Zero);
        }

        [Test]
        public void RejectsOverflowingPairWithoutLosingExactFit()
        {
            var stock = new[] { new Insert("A", int.MaxValue), new Insert("B", 1) };
            var result = RailExpoBridge.Select(Pallets, int.MaxValue, stock).Result;
            Assert.That(result.Ids, Is.EqualTo(new[] { "A" }));
            Assert.That(result.MissingMm, Is.Zero);
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            var unknown = RailExpoBridge.Select(null, -1, null);
            Assert.That(unknown.Status, Is.EqualTo(CargoFit.Verdict.Unknown));
            Assert.That(unknown.Result, Is.Null);
            var denied = RailExpoBridge.Select(CargoFit.Feature.None, -1, null);
            Assert.That(denied.Status, Is.EqualTo(CargoFit.Verdict.Incompatible));
            Assert.That(denied.Result, Is.Null);
        }

        [Test]
        public void InvalidDataIsDistinctFromShortage()
        {
            Assert.Throws<ArgumentNullException>(() => RailExpoBridge.Select(Pallets, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => RailExpoBridge.Select(Pallets, -1, Array.Empty<Insert>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => RailExpoBridge.Select(Pallets, 1, new[] { new Insert("A", 0) }));
            Assert.Throws<ArgumentException>(() => RailExpoBridge.Select(Pallets, 1, new[] { new Insert(" ", 1) }));
            Assert.Throws<ArgumentException>(() => RailExpoBridge.Select(Pallets, 1, new[] { new Insert("A", 1), new Insert("A", 2) }));
        }
    }
}
