using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenServiceQuote;

namespace Game.Tests.EditMode
{
    // B-3715: dane scenariusza WORKING_VALUE.
    public class B3715Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void RepeatedReceiptsChargeOncePerVisitAndKeepInputs()
        {
            var prices = new[] { new Rate("a", 30), new Rate("Z", 50) };
            var row = new Receipt("b", "a", 2, 9);
            var events = new[] { row, new Receipt("A", "Z", 1), row,
                new Receipt("b", "Z", 2), new Receipt("c", "x", 0, 7) };
            var q = Calculate(Pallets | CargoFit.Feature.LooseBulk, prices, events, 75);
            Assert.AreEqual(CargoFit.Verdict.Compatible, q.Verdict);
            Assert.AreEqual(Status.Quoted, q.State);
            Assert.AreEqual(2, q.Lines.Count);
            Assert.AreEqual("Z", q.Lines[0].Rate.KindId);
            Assert.AreEqual(3L, q.Lines[0].Pieces);
            Assert.AreEqual(150L, q.Lines[0].AmountGrosz);
            Assert.AreEqual("a", q.Lines[1].Rate.KindId);
            Assert.AreEqual(4L, q.Lines[1].Pieces);
            Assert.AreEqual(120L, q.Lines[1].AmountGrosz);
            Assert.AreEqual(2, q.ChargedStops.Count);
            Assert.AreEqual("A", q.ChargedStops[0]);
            Assert.AreEqual("b", q.ChargedStops[1]);
            Assert.AreEqual(270L, q.ItemsGrosz);
            Assert.AreEqual(150L, q.StopsGrosz);
            Assert.AreEqual(420L, q.TotalGrosz);
            Assert.AreEqual("a", prices[0].KindId);
            Assert.AreEqual(row, events[0]);
        }

        [Test]
        public void NoAcceptanceNeedsNoRates()
        {
            var empty = Array.Empty<Rate>();
            Assert.AreEqual(0L, Calculate(Pallets, empty, Array.Empty<Receipt>(), 5).TotalGrosz);
            var q = Calculate(Pallets, empty, new[] { new Receipt("s", "x", 0, 1) }, 5);
            Assert.AreEqual(0L, q.TotalGrosz);
            Assert.AreEqual(0, q.ChargedStops.Count);
            Assert.AreEqual(0, q.Lines.Count);
        }

        [Test]
        public void MissingRateBlocksEntireQuoteInOrdinalOrder()
        {
            var q = Calculate(Pallets, new[] { new Rate("A", 10) }, new[] {
                new Receipt("s", "A", 1), new Receipt("s", "a", 1), new Receipt("s", "Z", 1) }, 1);
            Assert.AreEqual(Status.MissingRate, q.State);
            Assert.AreEqual("Z", q.MissingKindId);
            Assert.AreEqual(null, q.TotalGrosz);
            Assert.AreEqual(0, q.Lines.Count);
            Assert.AreEqual(0, q.ChargedStops.Count);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            var unknown = Calculate(null, null, null, -1);
            var blocked = Calculate(CargoFit.Feature.None, null, null, -1);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Verdict);
            Assert.AreEqual(Status.CargoBlocked, unknown.State);
            Assert.AreEqual(Status.CargoBlocked, blocked.State);
            Assert.AreEqual(null, unknown.TotalGrosz);
            Assert.AreEqual(null, blocked.TotalGrosz);
        }

        static void Invalid(Result q)
        {
            Assert.AreEqual(Status.InvalidData, q.State);
            Assert.AreEqual(null, q.TotalGrosz);
            Assert.AreEqual(0, q.Lines.Count);
        }

        [Test]
        public void RejectsMalformedInputsBeforeMissingRates()
        {
            var rates = Array.Empty<Rate>();
            var rows = new[] { new Receipt("s", "a", 1) };
            Invalid(Calculate(Pallets, null, rows, 0));
            Invalid(Calculate(Pallets, rates, null, 0));
            Invalid(Calculate(Pallets, rates, rows, -1));
            Invalid(Calculate(Pallets, new[] { new Rate("a", 1), new Rate("a", 2) }, rows, 0));
            Invalid(Calculate(Pallets, new[] { new Rate(" ", 1) }, rows, 0));
            Invalid(Calculate(Pallets, new[] { new Rate("b", -1) }, rows, 0));
            foreach (var bad in new[] { new Receipt(null, "a", 0), new Receipt("s", "", 0),
                new Receipt("s", "a", -1), new Receipt("s", "a", 1, -1) })
                Invalid(Calculate(Pallets, rates, new[] { rows[0], bad }, 0));
        }

        [Test]
        public void FreeItemsStillTriggerFeeAndCountsExceedInt()
        {
            var row = new Receipt("s", "a", int.MaxValue);
            var q = Calculate(Pallets, new[] { new Rate("a", 0) }, new[] { row, row }, long.MaxValue);
            Assert.AreEqual(2L * int.MaxValue, q.Lines[0].Pieces);
            Assert.AreEqual(long.MaxValue, q.TotalGrosz);
        }

        [Test]
        public void RejectsOverflowInProductSubtotalsAndTotal()
        {
            var rates = new[] { new Rate("a", long.MaxValue), new Rate("b", 1) };
            var one = new Receipt("s", "a", 1);
            Invalid(Calculate(Pallets, rates, new[] { one, one }, 0));
            Invalid(Calculate(Pallets, rates, new[] { one, new Receipt("s", "b", 1) }, 0));
            Invalid(Calculate(Pallets, rates, new[] { one }, 1));
            Invalid(Calculate(Pallets, rates, new[] {
                new Receipt("s", "b", 1), new Receipt("t", "b", 1) }, long.MaxValue));
        }
    }
}
