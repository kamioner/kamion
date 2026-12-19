using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CulletBalance;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all example IDs, minutes and masses.
    public class B7715Tests
    {
        private const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        private static readonly Stock[] EmptyBin = { new Stock("A", 0, 0) };

        [Test]
        public void ReconcilesEachColorAndPreservesInputs()
        {
            var stocks = new[] { new Stock("b", 7, 5), new Stock("A", 10, 14) };
            var moves = new[]
            {
                new Movement("d", "A", 2879, Kind.Dispatch, 15),
                new Movement("n", "A", 2880, Kind.Receipt, 4),
                new Movement("p", "A", 1439, Kind.Dispatch, 99),
                new Movement("r", "A", 1440, Kind.Receipt, 20),
                new Movement("x", "A", 1450, Kind.Rejection, 3)
            };
            var original = (Movement[])moves.Clone();
            var result = Reconcile(Bulk | CargoFit.Feature.Pallets, 1, stocks, moves);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Completed, result.Status);
            Assert.AreEqual(2, result.Lines.Count);
            var line = result.Lines[0];
            Assert.AreEqual("A", line.Stock.ColorId);
            Assert.AreEqual(20, line.ReceivedG);
            Assert.AreEqual(3, line.RejectedG);
            Assert.AreEqual(15, line.DispatchedG);
            Assert.AreEqual(12, line.ExpectedG);
            Assert.AreEqual(2, line.DifferenceG);
            Assert.AreEqual(-2, result.Lines[1].DifferenceG);
            Assert.AreEqual(16, Reconcile(Bulk, 2, new[] { new Stock("A", 12, 16) }, moves).Lines[0].ExpectedG);
            Assert.AreEqual(original, moves);
            Assert.AreEqual("b", stocks[0].ColorId);
            Array.Reverse(moves);
            Assert.AreEqual(12, Reconcile(Bulk, 1, stocks, moves).Lines[0].ExpectedG);
        }

        [Test]
        public void OrdersTiesOrdinallyAndAllowsExactDepletion()
        {
            var moves = new[] { new Movement("a", "A", 0, Kind.Dispatch, 1),
                                new Movement("Z", "A", 0, Kind.Receipt, 1) };
            Assert.AreEqual(0, Reconcile(Bulk, 0, EmptyBin, moves).Lines[0].ExpectedG);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void LaterReceiptCannotRepairNegativeStock(int minute)
        {
            var moves = new[] { new Movement("a", "A", minute, Kind.Receipt, 1),
                                new Movement("Z", "A", 0, Kind.Rejection, 1) };
            var result = Reconcile(Bulk, 0, EmptyBin, moves);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Lines);
        }

        [TestCase(-1, CargoFit.Verdict.Unknown)]
        [TestCase(8, CargoFit.Verdict.Unknown)]
        [TestCase(0, CargoFit.Verdict.Incompatible)]
        public void ChecksFitBeforeData(int declaration, CargoFit.Verdict expected)
        {
            CargoFit.Feature? declared = declaration == -1 ? (CargoFit.Feature?)null : (CargoFit.Feature)declaration;
            var result = Reconcile(declared, -1, null, null);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.Blocked, result.Status);
            Assert.IsNull(result.Lines);
        }

        private static void Invalid(Stock[] stocks, Movement[] moves, long day = 0)
        {
            var result = Reconcile(Bulk, day, stocks, moves);
            Assert.AreEqual(Outcome.InvalidData, result.Status);
            Assert.IsNull(result.Lines);
        }

        [Test]
        public void ValidatesDayAndStockDefinitions()
        {
            var none = Array.Empty<Movement>();
            Invalid(null, none);
            Invalid(Array.Empty<Stock>(), none);
            Invalid(EmptyBin, null);
            Invalid(EmptyBin, none, -1);
            Invalid(EmptyBin, none, long.MaxValue / 1440);
            Invalid(new[] { default(Stock) }, none);
            Invalid(new[] { EmptyBin[0], EmptyBin[0] }, none);
            Invalid(new[] { new Stock("A", -1, 0) }, none);
            Invalid(new[] { new Stock("A", 0, -1) }, none);
            Assert.AreEqual(Outcome.Completed, Reconcile(Bulk, long.MaxValue / 1440 - 1, EmptyBin, none).Status);
        }

        [Test]
        public void ValidatesMovementsBeforeApplyingAny()
        {
            var first = new Movement("x", "A", 0, Kind.Dispatch, 1);
            Invalid(EmptyBin, new[] { first, first });
            Invalid(EmptyBin, new[] { new Movement(" ", "A", 0, Kind.Receipt, 1) });
            Invalid(EmptyBin, new[] { new Movement("x", "B", 0, Kind.Receipt, 1) });
            Invalid(EmptyBin, new[] { new Movement("x", "A", -1, Kind.Receipt, 1) });
            Invalid(EmptyBin, new[] { new Movement("x", "A", 0, (Kind)99, 1) });
            Invalid(EmptyBin, new[] { new Movement("x", "A", 0, Kind.Receipt, 0) });
            Invalid(EmptyBin, new[] { new Movement("x", "A", 0, Kind.Dispatch, -1) });
        }

        [Test]
        public void ChecksRunningMassAndTotalsSeparately()
        {
            var add = new Movement("x", "A", 2, Kind.Receipt, 1);
            Invalid(new[] { new Stock("A", long.MaxValue, 0) }, new[] { add });
            var full = new Movement("f", "A", 0, Kind.Receipt, long.MaxValue);
            Assert.AreEqual(-long.MaxValue, Reconcile(Bulk, 0, EmptyBin, new[] { full }).Lines[0].DifferenceG);
            Invalid(EmptyBin, new[] { full, new Movement("d", "A", 1, Kind.Dispatch, 1), add });
        }
    }
}
