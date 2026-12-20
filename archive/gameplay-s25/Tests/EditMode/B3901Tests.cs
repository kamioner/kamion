using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.PotatoHarvestPickup;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: sample weights and capacities in kg.
    public sealed class B3901Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        static readonly Mass[] None = Array.Empty<Mass>();

        [Test]
        public void IndependentBalancesAndOrdinalOrder()
        {
            var harvest = new[] { new Mass("a", 499), new Mass("Z", 1251), new Mass("B", 500) };
            var pickups = new[] { new Mass("Z", 100), new Mass("Z", 100) };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, 500, harvest, pickups);
            Assert.AreEqual(Status.Ready, result.State);
            Assert.AreEqual(3, result.Plots.Count);
            Assert.AreEqual("B", result.Plots[0].PlotId);
            Assert.AreEqual(1L, result.Plots[0].FullPallets);
            Assert.AreEqual(0L, result.Plots[0].RemainderKg);
            Assert.AreEqual("Z", result.Plots[1].PlotId);
            Assert.AreEqual(2L, result.Plots[1].FullPallets);
            Assert.AreEqual(51L, result.Plots[1].RemainderKg);
            Assert.AreEqual("a", result.Plots[2].PlotId);
            Assert.AreEqual(false, result.Plots[2].Ready);
            Assert.AreEqual(499L, result.Plots[2].RemainderKg);
            Assert.AreEqual("a", harvest[0].PlotId);
            Assert.AreEqual(1251L, harvest[1].Kg);
            Assert.AreEqual(100L, pickups[0].Kg);
        }

        [Test]
        public void PartialPlotsCannotBeCombined()
        {
            var harvest = new[] { new Mass("A", 499), new Mass("a", 501) };
            var result = Evaluate(Pallets, 500, harvest, new[] { new Mass("a", 2) });
            Assert.AreEqual(Status.NoFullPallet, result.State);
            Assert.AreEqual(499L, result.Plots[0].RemainderKg);
            Assert.AreEqual(499L, result.Plots[1].RemainderKg);
            Assert.AreEqual(Status.NoFullPallet, Evaluate(Pallets, 1, None, None).State);
        }

        [Test]
        public void ExcessReportsFirstOrdinalIdWithoutPartialResults()
        {
            var harvest = new[] { new Mass("Z", 1), new Mass("A", 5), new Mass("B", 100) };
            var pickups = new[] { new Mass("Z", 2), new Mass("A", 3), new Mass("A", 3) };
            var result = Evaluate(Pallets, 10, harvest, pickups);
            Assert.AreEqual(Status.OverPickup, result.State);
            Assert.AreEqual("A", result.ErrorPlotId);
            Assert.AreEqual(0, result.Plots.Count);
        }

        [Test]
        public void MaximumMassAndExhaustion()
        {
            var all = new Mass("A", long.MaxValue);
            var harvest = new[] { all };
            Assert.AreEqual(long.MaxValue, Evaluate(Pallets, 1, harvest, None).Plots[0].FullPallets);
            Assert.AreEqual(Status.NoFullPallet, Evaluate(Pallets, 1, harvest, harvest).State);
            var result = Evaluate(Pallets, 1, harvest, new[] { all, all, all });
            Assert.AreEqual(Status.OverPickup, result.State);
            Assert.AreEqual("A", result.ErrorPlotId);
        }

        [Test]
        public void CargoGatePrecedesInputValidation()
        {
            Assert.AreEqual(Status.Unknown, Evaluate(null, 0, null, null).State);
            Assert.AreEqual(Status.Unknown, Evaluate((CargoFit.Feature)9, 0, null, null).State);
            var blocked = Evaluate(CargoFit.Feature.LooseBulk, 0, null, null);
            Assert.AreEqual(Status.Incompatible, blocked.State);
            Assert.AreEqual(0, blocked.Plots.Count);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 0, null, null).State);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndReferences()
        {
            var a = new Mass("A", 1);
            var harvest = new[] { a };
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, null, None).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, harvest, null).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 0, harvest, None).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, -1, harvest, None).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, new[] { a, a }, None).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, new[] { new Mass(" ", 1) }, None).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, new[] { new Mass("A", -1) }, None).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, harvest, new[] { new Mass(null, 1) }).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, harvest, new[] { new Mass("A", 0) }).State);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, 1, harvest, new[] { new Mass("A", -1) }).State);
            var unknown = Evaluate(Pallets, 1, harvest, new[] { new Mass("B", 1) });
            Assert.AreEqual(Status.InvalidData, unknown.State);
            Assert.AreEqual("B", unknown.ErrorPlotId);
        }
    }
}
