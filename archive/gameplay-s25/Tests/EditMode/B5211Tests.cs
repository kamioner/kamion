using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessSpares;

namespace Game.Tests.EditMode
{
    // All scenario inputs are WORKING_VALUE.
    public class B5211Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Event Ask(string id, long at) => new Event(Kind.Request, id, at);
        private static Event Back(string id, long at) => new Event(Kind.Return, id, at);

        [Test]
        public void HandoverAcrossMidnight()
        {
            var events = new[] { Ask("X", 1438), Ask("a", 1439), Ask("Z", 1439),
                Ask("A", 1440), Back("X", 1442), Back("Z", 1445) };
            var run = Simulate(Pallets, 1, 1438, 1445, events);
            Assert.AreEqual(CargoFit.Verdict.Compatible, run.Status);
            var r = run.Result;
            Assert.AreEqual(0, r.Available);
            Assert.AreEqual(3, r.Issued.Count);
            Assert.AreEqual(0L, r.Issued[0].Minutes);
            Assert.AreEqual("Z", r.Issued[1].RequestId);
            Assert.AreEqual(3L, r.Issued[1].Minutes);
            Assert.AreEqual("a", r.Issued[2].RequestId);
            Assert.AreEqual(6L, r.Issued[2].Minutes);
            Assert.AreEqual("a", r.OnLoan[0]);
            Assert.AreEqual(1, r.Open.Count);
            Assert.AreEqual("A", r.Open[0].RequestId);
            Assert.AreEqual(5L, r.Open[0].Minutes);
        }

        [Test]
        public void SameMinutePreservesOrderAndInput()
        {
            var events = new[] { Ask("z", 0), Back("z", 0), Ask("A", 0), Back("A", 1) };
            var copy = (Event[])events.Clone();
            var first = Simulate(Pallets, 1, 0, 1, events).Result;
            var second = Simulate(Pallets, 1, 0, 1, events).Result;
            CollectionAssert.AreEqual(copy, events);
            CollectionAssert.AreEqual(first.Issued, second.Issued);
            Assert.AreEqual("z", first.Issued[0].RequestId);
            Assert.AreEqual(1, second.Available);
            Assert.AreEqual(0, second.OnLoan.Count);
        }

        [Test]
        public void EmptyStockAndMaximumWait()
        {
            var r = Simulate(Pallets, 0, 0, long.MaxValue, new[] { Ask("b", 0), Ask("a", 0) }).Result;
            Assert.AreEqual(0, r.Issued.Count);
            Assert.AreEqual("a", r.Open[0].RequestId);
            Assert.AreEqual(long.MaxValue, r.Open[1].Minutes);
        }

        [Test]
        public void MaximumStock()
        {
            var r = Simulate(Pallets, int.MaxValue, 0, 1, new[] { Ask("a", 0), Back("a", 1) }).Result;
            Assert.AreEqual(int.MaxValue, r.Available);
        }

        [Test]
        public void CargoBeforeValidation()
        {
            var unknown = Simulate(null, -1, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Result);
            var blocked = Simulate(CargoFit.Feature.Refrigeration, -1, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, blocked.Status);
            Assert.IsNull(blocked.Result);
        }

        [Test]
        public void RejectUnissuedAndRepeatedReturns()
        {
            Assert.Throws<ArgumentException>(() => Simulate(Pallets, 0, 0, 2,
                new[] { Ask("a", 0), Back("a", 1) }));
            Assert.Throws<ArgumentException>(() => Simulate(Pallets, 1, 0, 2,
                new[] { Ask("a", 0), Ask("b", 0), Back("a", 1), Back("a", 2) }));
        }

        [Test]
        public void InvalidDefinitions()
        {
            Assert.Throws<ArgumentNullException>(() => Simulate(Pallets, 1, 0, 1, null));
            Assert.Throws<ArgumentException>(() => Simulate(Pallets, 1, 0, 1, new[] { Ask(" ", 0) }));
            Assert.Throws<ArgumentException>(() => Simulate(Pallets, 1, 0, 1,
                new[] { Ask("a", 0), Back("a", 0), Ask("a", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, 1, 0, 1,
                new[] { new Event((Kind)99, "a", 0) }));
        }

        [Test]
        public void InvalidRanges()
        {
            var empty = Array.Empty<Event>();
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, -1, 0, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, 1, -1, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, 1, 2, 1, empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, 1, 0, 1, new[] { Ask("a", 1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, 1, 0, 2,
                new[] { Ask("a", 1), Back("a", 0) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Simulate(Pallets, 1, 0, 2,
                new[] { Ask("a", 1), Back("a", 3) }));
        }
    }
}
