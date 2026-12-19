using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.KilnTileReserve;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic lot IDs, tile identifiers, minutes and counts.
    public class B7113Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static readonly Tile Match = new Tile("leaf", "L", "F1");

        [Test]
        public void PoolsLotsAndReplaysWithoutChangingInputs()
        {
            var lots = new[] { new Stock("x", Match, 2), new Stock("y", Match, 1) };
            var claims = new[] { new Claim("A", 1441, Match, 3), new Claim("Z", 1439, Match, 2) };
            var first = Allocate(Pallets | CargoFit.Feature.Refrigeration, lots, claims);
            Assert.AreEqual(CargoFit.Verdict.Compatible, first.Status);
            Assert.AreEqual(2, first.Result.Count);
            Assert.AreEqual("Z", first.Result[0].Request.Id);
            Assert.AreEqual(2, first.Result[0].Issued);
            Assert.AreEqual(0, first.Result[0].Shortage);
            Assert.AreEqual("A", first.Result[1].Request.Id);
            Assert.AreEqual(1, first.Result[1].Issued);
            Assert.AreEqual(2, first.Result[1].Shortage);
            CollectionAssert.AreEqual(first.Result,
                Allocate(Pallets | CargoFit.Feature.Refrigeration, lots, claims).Result);
            Assert.AreEqual("A", claims[0].Id);
            Assert.AreEqual(2, lots[0].Units);
        }

        [Test]
        public void LastUnitGoesToOrdinalWinner()
        {
            var rows = Allocate(Pallets, new[] { new Stock("x", Match, 1) },
                new[] { new Claim("a", 0, Match, 1), new Claim("Z", 0, Match, 1) }).Result;
            Assert.AreEqual("Z", rows[0].Request.Id);
            Assert.AreEqual(1, rows[0].Issued);
            Assert.AreEqual("a", rows[1].Request.Id);
            Assert.AreEqual(0, rows[1].Issued);
            Assert.AreEqual(1, rows[1].Shortage);
        }

        [TestCase("leaf", "L", "F2")]
        [TestCase("leaf", "R", "F1")]
        [TestCase("Leaf", "L", "F1")]
        public void MismatchPreservesStockForNextClaim(string pattern, string side, string firing)
        {
            var other = new Tile(pattern, side, firing);
            var rows = Allocate(Pallets, new[] { new Stock("x", Match, 1) },
                new[] { new Claim("a", 0, other, 1), new Claim("b", 1, Match, 1) }).Result;
            Assert.AreEqual(1, rows[0].Shortage);
            Assert.AreEqual(1, rows[1].Issued);
        }

        [Test]
        public void CargoCheckPrecedesValidation()
        {
            var unknown = Allocate(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var invalid = Allocate((CargoFit.Feature)8, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, invalid.Status);
            Assert.IsNull(invalid.Result);
            var empty = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, empty.Status);
            Assert.IsNull(empty.Result);
        }

        [Test]
        public void RejectsInvalidDefinitions()
        {
            var lot = new Stock("x", Match, 0);
            var claim = new Claim("a", 0, Match, 1);
            var lots = new[] { lot };
            var claims = new[] { claim };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, claims));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { lot, lot }, claims));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { claim, claim }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Stock(" ", Match, 1) }, claims));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Claim(null, 0, Match, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Claim("b", 0, default, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, new[] { new Stock("x", Match, -1) }, claims));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, lots, new[] { new Claim("b", -1, Match, 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Allocate(Pallets, lots, new[] { new Claim("b", 0, Match, 0) }));
            Assert.AreEqual(1, Allocate(Pallets, lots, claims).Result[0].Shortage);
        }

        [Test]
        public void ChecksBalanceOverflow()
        {
            var max = new Stock("x", Match, long.MaxValue);
            var claims = new[] { new Claim("a", long.MaxValue, Match, long.MaxValue) };
            Assert.AreEqual(long.MaxValue, Allocate(Pallets, new[] { max }, claims).Result[0].Issued);
            Assert.Throws<OverflowException>(() =>
                Allocate(Pallets, new[] { max, new Stock("y", Match, 1) }, claims));
        }
    }
}
