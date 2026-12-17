using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GritCoverage;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional scenarios.
    public class B3402Tests
    {
        private const CargoFit.Feature bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void LargestRemainders()
        {
            Depot[] depots = new Depot[] { new Depot("A", 2, 7), new Depot("B", 1, 4), new Depot("C", 0, 2), new Depot("D", 8, 3) };
            var result = Allocate(bulk, 5, depots);
            Assert.That(result.State, Is.EqualTo(Status.Allocated));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(4));
            Assert.That(result.AllocationsKg["A"], Is.EqualTo(3));
            Assert.That(result.AllocationsKg["B"], Is.EqualTo(1));
            Assert.That(result.AllocationsKg["C"], Is.EqualTo(1));
            Assert.That(result.AllocationsKg["D"], Is.EqualTo(0));
        }

        [Test]
        public void TwoExtras()
        {
            Depot[] depots = new Depot[] { new Depot("A", 0, 1), new Depot("B", 0, 4), new Depot("C", 0, 5), new Depot("D", 0, 4) };
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.Allocated));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(4));
            Assert.That(result.AllocationsKg["A"], Is.EqualTo(0));
            Assert.That(result.AllocationsKg["B"], Is.EqualTo(1));
            Assert.That(result.AllocationsKg["C"], Is.EqualTo(1));
            Assert.That(result.AllocationsKg["D"], Is.EqualTo(0));
        }

        [Test]
        public void OrdinalTie()
        {
            Depot[] depots = new Depot[] { new Depot("a", 0, 5), new Depot("Z", 0, 5) };
            var result = Allocate(bulk, 1, depots);
            Assert.That(result.State, Is.EqualTo(Status.Allocated));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(2));
            Assert.That(result.AllocationsKg["a"], Is.EqualTo(0));
            Assert.That(result.AllocationsKg["Z"], Is.EqualTo(1));
            Assert.That(depots[0].Id, Is.EqualTo("a"));
            Assert.That(depots[0].StockKg, Is.EqualTo(0));
            Assert.That(depots[0].TargetKg, Is.EqualTo(5));
        }

        [Test]
        public void ReverseTie()
        {
            Depot[] depots = new Depot[] { new Depot("Z", 0, 5), new Depot("a", 0, 5) };
            var result = Allocate(bulk, 1, depots);
            Assert.That(result.State, Is.EqualTo(Status.Allocated));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(2));
            Assert.That(result.AllocationsKg["Z"], Is.EqualTo(1));
            Assert.That(result.AllocationsKg["a"], Is.EqualTo(0));
        }

        [Test]
        public void Surplus()
        {
            Depot[] depots = new Depot[] { new Depot("B", 3, 5), new Depot("A", 0, 3) };
            var result = Allocate(bulk, 10, depots);
            Assert.That(result.State, Is.EqualTo(Status.Allocated));
            Assert.That(result.UnspentKg, Is.EqualTo(5));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(2));
            Assert.That(result.AllocationsKg["B"], Is.EqualTo(2));
            Assert.That(result.AllocationsKg["A"], Is.EqualTo(3));
        }

        [Test]
        public void Full()
        {
            Depot[] depots = new Depot[] { new Depot("A", 4, 4) };
            var result = Allocate(bulk, 4, depots);
            Assert.That(result.State, Is.EqualTo(Status.NoAllocation));
            Assert.That(result.UnspentKg, Is.EqualTo(4));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(1));
            Assert.That(result.AllocationsKg["A"], Is.EqualTo(0));
        }

        [Test]
        public void Empty()
        {
            Depot[] depots = new Depot[] {  };
            var result = Allocate(bulk, 3, depots);
            Assert.That(result.State, Is.EqualTo(Status.NoAllocation));
            Assert.That(result.UnspentKg, Is.EqualTo(3));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void ZeroStock()
        {
            Depot[] depots = new Depot[] { new Depot("A", 1, 4) };
            var result = Allocate(bulk, 0, depots);
            Assert.That(result.State, Is.EqualTo(Status.NoAllocation));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(1));
            Assert.That(result.AllocationsKg["A"], Is.EqualTo(0));
        }

        [Test]
        public void WideMath()
        {
            Depot[] depots = new Depot[] { new Depot("B", 0, 2147483647), new Depot("A", 0, 2147483647) };
            var result = Allocate(bulk, 2147483647, depots);
            Assert.That(result.State, Is.EqualTo(Status.Allocated));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(2));
            Assert.That(result.AllocationsKg["B"], Is.EqualTo(1073741823));
            Assert.That(result.AllocationsKg["A"], Is.EqualTo(1073741824));
        }

        [Test]
        public void Unknown()
        {
            Depot[] depots = new Depot[] { new Depot("A", 0, 1) };
            var result = Allocate(null, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.Unknown));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void UnsupportedBit()
        {
            Depot[] depots = null;
            var result = Allocate((CargoFit.Feature)8, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.Unknown));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void Incompatible()
        {
            Depot[] depots = new Depot[] { new Depot("A", 0, 1) };
            var result = Allocate(CargoFit.Feature.Pallets, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.Incompatible));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeSupply()
        {
            Depot[] depots = new Depot[] { new Depot("A", 0, 1) };
            var result = Allocate(bulk, -1, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(0));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeStock()
        {
            Depot[] depots = new Depot[] { new Depot("A", -1, 1) };
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void NegativeTarget()
        {
            Depot[] depots = new Depot[] { new Depot("A", 0, -1) };
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void MissingList()
        {
            Depot[] depots = null;
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void Blank()
        {
            Depot[] depots = new Depot[] { new Depot(" ", 0, 1) };
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void NullId()
        {
            Depot[] depots = new Depot[] { new Depot(null, 0, 1) };
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }

        [Test]
        public void Duplicate()
        {
            Depot[] depots = new Depot[] { new Depot("A", 0, 1), new Depot("A", 1, 1) };
            var result = Allocate(bulk, 2, depots);
            Assert.That(result.State, Is.EqualTo(Status.InvalidInput));
            Assert.That(result.UnspentKg, Is.EqualTo(2));
            Assert.That(result.AllocationsKg.Count, Is.EqualTo(0));
        }
    }
}
