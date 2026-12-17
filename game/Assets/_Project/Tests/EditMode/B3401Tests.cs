using Game.Gameplay;
using static Game.Gameplay.GritRunout;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    public class B3401Tests
    {
        // WORKING_VALUE: fictional scenarios.
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;

        [Test]
        public void FirstBelowReserve()
        {
            var input = new[] { new Depot("B", 30, 10, 5), new Depot("A", 17, 10, 3), new Depot("C", 12, 10, 0) };
            var r = Evaluate(Bulk, input);
            Assert.AreEqual(Outcome.Threat, r.Status);
            Assert.AreEqual("A", r.FirstId);
            Assert.AreEqual(3L, r.FirstMinute);
            Assert.AreEqual(3L, r.Minutes["A"]);
            Assert.AreEqual(5L, r.Minutes["B"]);
            Assert.AreEqual(null, r.Minutes["C"]);
            Assert.AreEqual("B", input[0].Id);
            Assert.AreEqual(30L, input[0].StockKg);
        }

        [Test]
        public void EqualAndIdle()
        {
            var r = Evaluate(Bulk, new[] { new Depot("A", 10, 10, 0) });
            Assert.AreEqual(Outcome.NoThreat, r.Status);
            Assert.AreEqual(null, r.Minutes["A"]);
            Assert.AreEqual(null, r.FirstMinute);
            Assert.AreEqual(null, r.FirstId);
        }

        [Test]
        public void AlreadyBelow()
        {
            Assert.AreEqual(0L, Evaluate(Bulk, new[] { new Depot("A", 9, 10, 0) }).FirstMinute);
        }

        [Test]
        public void OrdinalTie()
        {
            var r = Evaluate(Bulk, new[] { new Depot("a", 10, 10, 1), new Depot("Z", 10, 10, 2) });
            Assert.AreEqual("Z", r.FirstId);
            Assert.AreEqual(1L, r.FirstMinute);
        }

        [Test]
        public void Empty()
        {
            Assert.AreEqual(Outcome.NoThreat, Evaluate(Bulk, new Depot[0]).Status);
        }

        [Test]
        public void CargoGate()
        {
            var unknown = Evaluate(null, null);
            var incompatible = Evaluate(CargoFit.Feature.Pallets, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.Minutes);
            Assert.AreEqual(Outcome.Incompatible, incompatible.Status);
            Assert.AreEqual(null, incompatible.Minutes);
        }

        [Test]
        public void BadData()
        {
            Assert.AreEqual(Outcome.InvalidInput, Evaluate(Bulk, null).Status);
            var valid = new Depot("A", 0, 1, 0);
            foreach (var bad in new[] { valid, default(Depot), new Depot(" ", 0, 0, 0),
                new Depot(" B", 0, 0, 0), new Depot("B", -1, 0, 0),
                new Depot("B", 0, -1, 0), new Depot("B", 0, 0, -1) })
            {
                var r = Evaluate(Bulk, new[] { valid, bad });
                Assert.AreEqual(Outcome.InvalidInput, r.Status);
                Assert.AreEqual(null, r.Minutes);
            }
        }

        [Test]
        public void Range()
        {
            Assert.AreEqual(long.MaxValue, Evaluate(Bulk, new[] { new Depot("A", long.MaxValue, 1, 1) }).FirstMinute);
            Assert.AreEqual(Outcome.InvalidInput, Evaluate(Bulk, new[] { new Depot("A", long.MaxValue, 0, 1) }).Status);
        }
    }
}
