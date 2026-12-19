using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PuzzleDepotReturns;

namespace Game.Tests.EditMode
{
    public sealed class B7613Tests
    {
        // WORKING_VALUE: synthetic serials, stores and prices in grosze.
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void PriceChangePreservesHistoricalAmountsAndScanOrder()
        {
            long price = 1299;
            var first = new Line("Z", "K", price, true);
            price = 1701;
            var lines = new[] { new Line("A", "K", price, true), first };
            var scans = new[] { new Scan("Z", "K"), new Scan("A", "K"), new Scan("Z", "K") };
            var batch = Settle(Pallets, lines, scans);
            Assert.AreEqual(CargoFit.Verdict.Compatible, batch.Status);
            Assert.AreEqual(3000L, batch.Result.TotalGrosze);
            var d = batch.Result.Decisions;
            Assert.AreEqual(3, d.Count);
            Assert.AreEqual((scans[0], Outcome.Credited, 1299L), d[0]);
            Assert.AreEqual((scans[1], Outcome.Credited, 1701L), d[1]);
            Assert.AreEqual((scans[2], Outcome.AlreadyCredited, 0L), d[2]);
            Assert.AreEqual("A", lines[0].BoxId);
            Assert.AreEqual("Z", scans[0].BoxId);
            Assert.AreEqual(3000L, Settle(Pallets, lines, scans).Result.TotalGrosze);
        }

        [Test]
        public void WrongStoreDoesNotConsumeCredit()
        {
            var lines = new[] { new Line("X", "K", 15, true) };
            var scans = new[] { new Scan("X", "k"), new Scan("x", "K"), new Scan("X", "K") };
            var result = Settle(Pallets, lines, scans).Result;
            Assert.AreEqual((scans[0], Outcome.WrongStore, 0L), result.Decisions[0]);
            Assert.AreEqual((scans[1], Outcome.UnknownBox, 0L), result.Decisions[1]);
            Assert.AreEqual(Outcome.Credited, result.Decisions[2].Outcome);
            Assert.AreEqual(15L, result.TotalGrosze);
        }

        [Test]
        public void UnpaidAndPriorCreditsAreRefused()
        {
            var lines = new[] { new Line("A", "K", 1, false), new Line("B", "K", 3, true, true) };
            var scans = new[] { new Scan("A", "K"), new Scan("B", "K") };
            var result = Settle(Pallets, lines, scans).Result;
            Assert.AreEqual(0L, result.TotalGrosze);
            Assert.AreEqual(Outcome.Unpaid, result.Decisions[0].Outcome);
            Assert.AreEqual(Outcome.AlreadyCredited, result.Decisions[1].Outcome);
        }

        [Test]
        public void RejectsDuplicateDefinitionsAndInvalidHistory()
        {
            var line = new Line("X", "K", 1, true);
            var empty = Array.Empty<Scan>();
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { line, line }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { line, new Line("X", "L", 2, true) }, empty));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new[] { new Line("X", "K", 1, false, true) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { new Line("X", "K", 0, true) }, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Settle(Pallets, new[] { new Line("X", "K", -1, true) }, empty));
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var empty = Array.Empty<Line>();
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, null, Array.Empty<Scan>()));
            Assert.Throws<ArgumentNullException>(() => Settle(Pallets, empty, null));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, new Line[1], Array.Empty<Scan>()));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, empty, new[] { new Scan(" ", "K") }));
            Assert.Throws<ArgumentException>(() => Settle(Pallets, empty, new[] { new Scan("X", " K") }));
        }

        [Test]
        public void OnlyNewCreditsCountTowardsOverflow()
        {
            var lines = new[] { new Line("X", "K", long.MaxValue, true), new Line("Y", "K", 1, true) };
            var x = new Scan("X", "K");
            Assert.AreEqual(long.MaxValue, Settle(Pallets, lines, new[] { x, x }).Result.TotalGrosze);
            Assert.Throws<OverflowException>(() => Settle(Pallets, lines, new[] { x, new Scan("Y", "K") }));
        }

        [Test]
        public void MissingDeclaration()
        {
            var batch = Settle(null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, batch.Status);
            Assert.IsNull(batch.Result);
        }

        [Test]
        public void NoPalletSupport()
        {
            var batch = Settle(CargoFit.Feature.Refrigeration, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, batch.Status);
            Assert.IsNull(batch.Result);
        }
    }
}
