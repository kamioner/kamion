using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessSets;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic recipes, stock and orders.
    public class B5202Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [TestCase(15, 1, 7, 1, false)]
        [TestCase(16, 2, 0, 0, true)]
        [TestCase(24, 3, 0, 0, true)]
        [TestCase(0, 0, 0, 16, false)]
        public void PawnsAreNotInterchangeable(int white, int sets, int rest, int missing, bool feasible)
        {
            var rows = new[] {
                new Piece("W", "pawn", 8, white), new Piece("B", "pawn", 8, 32),
                new Piece("W", "king", 1, 3), new Piece("B", "king", 1, 4)
            };
            var (status, plan) = Calculate(Pallets | CargoFit.Feature.Refrigeration, 2, rows);
            Assert.That(status, Is.EqualTo(CargoFit.Verdict.Compatible));
            Assert.That(plan.CompleteSets, Is.EqualTo(sets));
            Assert.That(plan.CanFulfill, Is.EqualTo(feasible));
            var b = plan.Balances;
            Assert.That(b.Count, Is.EqualTo(4));
            Assert.That(b[3].ColorId, Is.EqualTo("W"));
            Assert.That(b[3].KindId, Is.EqualTo("pawn"));
            Assert.That(b[3].Remaining, Is.EqualTo(rest));
            Assert.That(b[3].Missing, Is.EqualTo(missing));
            Assert.That(b[1].Remaining, Is.EqualTo(32 - 8 * sets));
            Assert.That(b[1].Missing, Is.Zero);
            Assert.That(b[2].Remaining, Is.EqualTo(3 - sets));
        }

        [Test]
        public void RepeatableOrdinalBalancesWithoutSortingInput()
        {
            var rows = new[] { new Piece("a", "K", 1, 9), new Piece("Z", "K", 2, 1) };
            var first = Calculate(Pallets, 1, rows).Result;
            var second = Calculate(Pallets, 1, rows).Result;
            Assert.That(rows[0].ColorId, Is.EqualTo("a"));
            Assert.That(first.Balances[0].ColorId, Is.EqualTo("Z"));
            Assert.That(first.Balances[0].Missing, Is.EqualTo(1));
            Assert.That(first.CompleteSets, Is.Zero);
            Assert.That(second.CompleteSets, Is.EqualTo(first.CompleteSets));
            Assert.That(second.Balances, Is.EqualTo(first.Balances));
        }

        [TestCase(null, CargoFit.Verdict.Unknown)]
        [TestCase(9, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        [TestCase(2, CargoFit.Verdict.Incompatible)]
        public void FitComesFirst(int? mask, CargoFit.Verdict expected)
        {
            var response = Calculate((CargoFit.Feature?)mask, -1, null);
            Assert.That(response.Status, Is.EqualTo(expected));
            Assert.That(response.Result, Is.Null);
        }

        [TestCase(null, "pawn")]
        [TestCase("W", " ")]
        [TestCase("", "king")]
        public void RejectMissingIds(string color, string kind)
        {
            Assert.Throws<ArgumentException>(() =>
                Calculate(Pallets, 1, new[] { new Piece(color, kind, 1, 1) }));
        }

        [Test]
        public void RejectInvalidRecipesAndOrders()
        {
            var p = new Piece("W", "pawn", 1, 1);
            Assert.Throws<ArgumentNullException>(() => Calculate(Pallets, 1, null));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, Array.Empty<Piece>()));
            Assert.Throws<ArgumentException>(() => Calculate(Pallets, 1, new[] { p, new Piece("W", "pawn", 2, 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, -1, new[] { p }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, new[] { new Piece("W", "K", 0, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(Pallets, 1, new[] { new Piece("W", "K", 1, -1) }));
        }

        [Test]
        public void CheckedOrderAndZeroDemand()
        {
            var rows = new[] { new Piece("W", "K", 2, long.MaxValue) };
            Assert.Throws<OverflowException>(() => Calculate(Pallets, long.MaxValue, rows));
            var plan = Calculate(Pallets, 0, rows).Result;
            Assert.That(plan.CanFulfill, Is.True);
            Assert.That(plan.CompleteSets, Is.EqualTo(long.MaxValue / 2));
            Assert.That(plan.Balances[0].Remaining, Is.EqualTo(1));
            Assert.That(plan.Balances[0].Missing, Is.Zero);
        }
    }
}
