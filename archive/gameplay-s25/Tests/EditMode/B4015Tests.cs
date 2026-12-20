using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.NewsprintMargin;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic tariffs, receipts and fuel.
    public class B4015Tests
    {
        const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void MultipleReceiptsUsePointRatesAndOneFuelCharge()
        {
            var rates = new[] { new Rate("a", 3, 5), new Rate("Z", 7, 11) };
            var events = new[] { new Receipt("a", 10, 1), new Receipt("Z", 4, 2), new Receipt("a", 2, 3) };
            var r = Calculate(Pallets | CargoFit.Feature.LooseBulk, rates, events, 150, 501);
            Assert.AreEqual(Decision.Calculated, r.Status);
            Assert.AreEqual(2, r.Points.Count);
            Assert.AreEqual("Z", r.Points[0].Id);
            Assert.AreEqual(28L, r.Points[0].FreightGr);
            Assert.AreEqual(22L, r.Points[0].ReturnsGr);
            Assert.AreEqual("a", r.Points[1].Id);
            Assert.AreEqual(36L, r.Points[1].FreightGr);
            Assert.AreEqual(20L, r.Points[1].ReturnsGr);
            Assert.AreEqual(64L, r.FreightGr);
            Assert.AreEqual(42L, r.ReturnsGr);
            Assert.AreEqual(75L, r.FuelGr);
            Assert.AreEqual(31L, r.MarginGr);
            Assert.AreEqual("a", rates[0].Id);
            Assert.AreEqual(10L, events[0].AcceptedCopies);
        }

        [Test]
        public void LossRetainsComponents()
        {
            var r = Calculate(Pallets, new[] { new Rate("A", 2, 3) }, new[] { new Receipt("A", 1, 1) }, 1001, 500);
            Assert.AreEqual(Decision.Calculated, r.Status);
            Assert.AreEqual(2L, r.FreightGr);
            Assert.AreEqual(3L, r.ReturnsGr);
            Assert.AreEqual(501L, r.FuelGr);
            Assert.AreEqual(-496L, r.MarginGr);
        }

        [Test]
        public void FuelRoundsOnceEvenWithoutReceipts()
        {
            var rates = new[] { new Rate("A", 0, 0) };
            var empty = new Receipt[0];
            Assert.AreEqual(0L, Calculate(Pallets, rates, empty, 1, 499).FuelGr);
            Assert.AreEqual(-1L, Calculate(Pallets, rates, empty, 1, 500).MarginGr);
            Assert.AreEqual(1L, Calculate(Pallets, rates, empty, 1, 501).FuelGr);
            Assert.AreEqual(long.MaxValue, Calculate(Pallets, rates, empty, long.MaxValue, 1000).FuelGr);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            Assert.AreEqual(Decision.Unknown, Calculate(null, null, null, -1, -1).Status);
            Assert.AreEqual(Decision.Unknown, Calculate((CargoFit.Feature)9, null, null, -1, -1).Status);
            Assert.AreEqual(Decision.Incompatible, Calculate(CargoFit.Feature.None, null, null, -1, -1).Status);
        }

        [Test]
        public void InvalidDefinitionsAndEventsDifferFromEmptyPlan()
        {
            var a = new Rate("A", 1, 1);
            var rates = new[] { a };
            var empty = new Receipt[0];
            var bad = Decision.InvalidData;
            Assert.AreEqual(Decision.Infeasible, Calculate(Pallets, new Rate[0], empty, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, null, empty, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, null, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, new[] { a, a }, empty, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, new[] { new Rate(" ", 1, 1) }, empty, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, new[] { new Rate("A", -1, 1) }, empty, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, new[] { new Rate("A", 1, -1) }, empty, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { new Receipt("", 1, 1) }, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { new Receipt("a", 1, 1) }, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { new Receipt("A", -1, 1) }, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { new Receipt("A", 1, -1) }, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, empty, -1, 1).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, empty, 1, -1).Status);
        }

        [Test]
        public void OverflowRejectsEntireCalculation()
        {
            var rates = new[] { new Rate("A", long.MaxValue, 1) };
            var one = new Receipt("A", 1, 0);
            var bad = Decision.InvalidData;
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { new Receipt("A", 2, 0) }, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { one, one }, 0, 0).Status);
            Assert.AreEqual(bad, Calculate(Pallets, rates, new[] { new Receipt("A", 1, 1) }, 0, 0).Status);
            var r = Calculate(Pallets, rates, new[] { one }, long.MaxValue, long.MaxValue);
            Assert.AreEqual(bad, r.Status);
            Assert.AreEqual(0, r.Points.Count);
        }
    }
}
