using Game.Gameplay;
using static Game.Gameplay.BikeDepotSurplus;
using Feature = Game.Gameplay.CargoFit.Feature;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B3003Tests
    {
        // WORKING_VALUE
        static readonly Depot near = new Depot("A", 100, 8, 2, 3);
        static readonly Depot far = new Depot("B", 200, 9, 2, 3);
        static readonly Depot distant = new Depot("C", 300, 10, 0, 0);

        [Test]
        public void RespectsMinimum()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { near, far, distant });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.DepotId, Is.EqualTo("B"));
            Assert.That(result.StockAfter, Is.EqualTo(5));
        }

        [Test]
        public void NoSplit()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { near, new Depot("D", 5, 3, 0, 0) });
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void OrdinalTie()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { new Depot("a", 200, 8, 0, 0), new Depot("Z", 200, 7, 0, 0) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.DepotId, Is.EqualTo("Z"));
            Assert.That(result.StockAfter, Is.EqualTo(3));
        }

        [Test]
        public void Nearest()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { distant, far });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.DepotId, Is.EqualTo("B"));
            Assert.That(result.StockAfter, Is.EqualTo(5));
        }

        [Test]
        public void UnknownFirst()
        {
            var result = BikeDepotSurplus.Select(null, 0, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Unknown));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void IncompatibleFirst()
        {
            var result = BikeDepotSurplus.Select(Feature.None, 0, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.Incompatible));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void MissingList()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, null);
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void EmptyList()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] {  });
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void InvalidBatch()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 0, new Depot[] { far });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void Duplicate()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { far, far });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void Blank()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { far, new Depot(" ", 0, 4, 0, 0) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void Negative()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { new Depot("X", -1, 4, 0, 0) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void Overblocked()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { new Depot("X", 0, 4, 5, 0) });
            Assert.That(result.Status, Is.EqualTo(Outcome.InvalidInput));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void LargeReserve()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, 4, new Depot[] { new Depot("X", 0, int.MaxValue, int.MaxValue, int.MaxValue) });
            Assert.That(result.Status, Is.EqualTo(Outcome.NoSolution));
            Assert.That(result.DepotId, Is.Null);
            Assert.That(result.StockAfter, Is.Null);
        }

        [Test]
        public void MaxBatch()
        {
            var result = BikeDepotSurplus.Select(Feature.Pallets, int.MaxValue, new Depot[] { new Depot("X", int.MaxValue, int.MaxValue, 0, 0) });
            Assert.That(result.Status, Is.EqualTo(Outcome.Selected));
            Assert.That(result.DepotId, Is.EqualTo("X"));
            Assert.That(result.StockAfter, Is.EqualTo(0));
        }
    }
}
