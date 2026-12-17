using NUnit.Framework;
using Game.Gameplay;
using F = Game.Gameplay.CargoFit.Feature;
using S = Game.Gameplay.PickupOrder.Status;
using Stop = Game.Gameplay.PickupOrder.Stop;

namespace Game.Tests.EditMode
{
    public class B2310Tests
    {
        // WORKING_VALUE: id, ready, service, from start, to goal.
        static readonly Stop A = new Stop("A", 40, 5, 2, 6);
        static readonly Stop B = new Stop("B", 0, 4, 10, 2);
        static readonly Stop Zero = new Stop("a", 0, 0, 0, 0);

        [Test]
        public void WaitingReversesChoice()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, A, B, 3, 7);
            Assert.AreEqual(S.Compared, result.State);
            Assert.AreEqual("B", result.FirstId);
            Assert.AreEqual(54L, result.ArrivalAB);
            Assert.AreEqual(51L, result.ArrivalBA);
        }

        [Test]
        public void ReadyOnArrival()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, new Stop("A", 2, 5, 2, 6), B, 3, 7);
            Assert.AreEqual(S.Compared, result.State);
            Assert.AreEqual("A", result.FirstId);
            Assert.AreEqual(16L, result.ArrivalAB);
            Assert.AreEqual(32L, result.ArrivalBA);
        }

        [Test]
        public void OrdinalTie()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, Zero, new Stop("Z", 0, 0, 0, 0), 0, 0);
            Assert.AreEqual(S.Compared, result.State);
            Assert.AreEqual("Z", result.FirstId);
            Assert.AreEqual(0L, result.ArrivalAB);
            Assert.AreEqual(0L, result.ArrivalBA);
        }

        [Test]
        public void MissingReverse()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, A, B, 3, null);
            Assert.AreEqual(S.Incomplete, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void MissingService()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, new Stop("A", 0, null, 2, 6), B, 3, 7);
            Assert.AreEqual(S.Incomplete, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void Negative()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, A, B, -1, 7);
            Assert.AreEqual(S.Invalid, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void Duplicate()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, A, A, 3, 7);
            Assert.AreEqual(S.Invalid, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void ServiceOverflow()
        {
            var result = PickupOrder.Compare(F.Pallets, 0, new Stop("A", long.MaxValue, 1, 2, 6), B, 3, 7);
            Assert.AreEqual(S.Overflow, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void ReverseOverflow()
        {
            var result = PickupOrder.Compare(F.Pallets, long.MaxValue - 20, A, B, 3, 7);
            Assert.AreEqual(S.Overflow, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void UnknownDeclaration()
        {
            var result = PickupOrder.Compare(null, 0, A, B, 3, 7);
            Assert.AreEqual(S.Unknown, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }

        [Test]
        public void EmptyDeclaration()
        {
            var result = PickupOrder.Compare(F.None, 0, A, B, 3, 7);
            Assert.AreEqual(S.Incompatible, result.State);
            Assert.AreEqual(null, result.FirstId);
            Assert.AreEqual(null, result.ArrivalAB);
            Assert.AreEqual(null, result.ArrivalBA);
        }
    }
}
