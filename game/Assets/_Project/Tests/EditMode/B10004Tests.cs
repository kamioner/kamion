using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.CurlingBroomLots;

namespace Game.Tests.EditMode
{
    // Fictional scenario data (WORKING_VALUE).
    public class B10004Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UsesCurrentStockAndOrdinalTiesInRegistrationOrder()
        {
            var lots = new[] { new Lot("a", 1200, 5), new Lot("Z", 1200, 5),
                new Lot("B", 1200, 8), new Lot("C", 1100, 3) };
            var queue = new[] { new Request("T9", 1200, 6), new Request("T2", 1200, 2),
                new Request("T1", 1200, 3), new Request("T4", 1300, 1),
                new Request("T3", 1200, 6) };
            var result = Allocate(Pallets | CargoFit.Feature.LooseBulk, lots, queue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Status);
            Assert.AreEqual(new[] { ("T9", "B"), ("T2", "B"), ("T1", "Z") }, result.Allocation.Issued);
            Assert.AreEqual(new[] { queue[3], queue[4] }, result.Allocation.Unfilled);
        }

        [Test]
        public void RejectionLeavesBothLotsIntact()
        {
            var lots = new[] { new Lot("A", 1200, 4), new Lot("B", 1200, 3) };
            var first = new Request("Z", 1200, 7);
            var result = Allocate(Pallets, lots, new[] { first, new Request("Y", 1200, 4),
                new Request("X", 1200, 3) }).Allocation;
            Assert.AreEqual(new[] { first }, result.Unfilled);
            Assert.AreEqual(new[] { ("Y", "A"), ("X", "B") }, result.Issued);
        }

        [Test]
        public void RepeatDoesNotMutateInputsOrOverflow()
        {
            var lot = new Lot("A", int.MaxValue, int.MaxValue);
            var request = new Request("X", int.MaxValue, int.MaxValue);
            var lots = new[] { lot };
            var queue = new[] { request, new Request("Y", int.MaxValue, 1) };
            var first = Allocate(Pallets, lots, queue).Allocation;
            var second = Allocate(Pallets, lots, queue).Allocation;
            Assert.AreEqual(new[] { ("X", "A") }, first.Issued);
            Assert.AreEqual(new[] { queue[1] }, first.Unfilled);
            Assert.AreEqual(first.Issued, second.Issued);
            Assert.AreEqual(first.Unfilled, second.Unfilled);
            Assert.AreEqual(lot, lots[0]);
            Assert.AreEqual(request, queue[0]);
        }

        [Test]
        public void ChecksPalletsBeforeInputs()
        {
            var unknown = Allocate(null, null, null);
            var incompatible = Allocate(CargoFit.Feature.None, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Status);
            Assert.IsNull(unknown.Allocation);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Status);
            Assert.IsNull(incompatible.Allocation);
        }

        [Test]
        public void RejectsInvalidData()
        {
            var lots = new[] { new Lot("A", 1200, 4) };
            var queue = new[] { new Request("X", 1200, 2) };
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, null, queue));
            Assert.Throws<ArgumentNullException>(() => Allocate(Pallets, lots, null));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { lots[0], lots[0] }, queue));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { queue[0], queue[0] }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot(" ", 1, 1) }, queue));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request(null, 1, 1) }));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, new[] { new Lot("A", 0, 1) }, queue));
            Assert.Throws<ArgumentException>(() => Allocate(Pallets, lots, new[] { new Request("X", 1, -1) }));
        }
    }
}
