using System;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.GritGateQueue;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario times in simulation minutes.
    public class B3409Tests
    {
        const CargoFit.Feature Bulk = CargoFit.Feature.LooseBulk;
        static readonly long[] Empty = Array.Empty<long>();

        [Test]
        public void BusyGateBeatsSlowEmptyGate()
        {
            var ahead = new long[] { 3, 5 };
            var gates = new[] {
                new Gate("A", 0, 150, 0, Empty, 20),
                new Gate("B", 0, 150, 2, ahead, 4),
                new Gate("C", 0, 150, 0, Empty, 1, true)
            };
            var result = Choose(Bulk, 100, gates);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual("B", result.GateId);
            Assert.AreEqual(10L, result.WaitMinutes);
            Assert.AreEqual(114L, result.FinishMinute);
            Assert.AreEqual(new long[] { 3, 5 }, ahead);
            Assert.AreEqual("A", gates[0].Id);
        }

        [Test]
        public void WaitIncludesOpeningAndFinishMayEqualClose()
        {
            var result = Choose(Bulk, 8, new[] { new Gate("X", 10, 15, 0, Empty, 5) });
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(2L, result.WaitMinutes);
            Assert.AreEqual(15L, result.FinishMinute);
        }

        [Test]
        public void EqualFinishUsesOrdinalRegardlessOfOrder()
        {
            var a = new Gate("a", 0, 10, 0, Empty, 10);
            var z = new Gate("Z", 0, 10, 5, Empty, 5);
            Assert.AreEqual("Z", Choose(Bulk, 0, new[] { a, z }).GateId);
            Assert.AreEqual("Z", Choose(Bulk, 0, new[] { z, a }).GateId);
        }

        [Test]
        public void NoAvailableGate()
        {
            Assert.AreEqual(Outcome.NoSolution, Choose(Bulk, 0, Array.Empty<Gate>()).Status);
            var result = Choose(Bulk, 10, new[] {
                new Gate("X", 0, 10, 0, Empty, 1),
                new Gate("Y", 0, 20, 0, Empty, 1, true)
            });
            Assert.AreEqual(Outcome.NoSolution, result.Status);
            Assert.IsNull(result.GateId);
            Assert.IsNull(result.WaitMinutes);
            Assert.IsNull(result.FinishMinute);
        }

        [Test]
        public void CargoFitPrecedesPlanning()
        {
            Assert.AreEqual(Outcome.Unknown, Choose(null, -1, null).Status);
            Assert.AreEqual(Outcome.Unknown, Choose((CargoFit.Feature)8, 0, null).Status);
            Assert.AreEqual(Outcome.Incompatible, Choose(CargoFit.Feature.Pallets, 0, null).Status);
            Assert.AreEqual(Outcome.InvalidInput, Choose(Bulk, 0, null).Status);
        }

        [Test]
        public void InvalidDataRejectsEvenAnOtherwiseFeasiblePlan()
        {
            var valid = new Gate("A", 0, 10, 0, Empty, 1);
            Assert.AreEqual(Outcome.InvalidInput, Choose(Bulk, -1, new[] { valid }).Status);
            foreach (var bad in new[] {
                valid, new Gate(" ", 0, 10, 0, Empty, 1),
                new Gate("B", 2, 2, 0, Empty, 1),
                new Gate("B", -1, 10, 0, Empty, 1),
                new Gate("B", 0, 10, -1, Empty, 1),
                new Gate("B", 0, 10, 0, null, 1),
                new Gate("B", 0, 10, 0, new long[] { -1 }, 1),
                new Gate("B", 0, 10, 0, Empty, 0)
            })
                Assert.AreEqual(Outcome.InvalidInput, Choose(Bulk, 0, new[] { valid, bad }).Status);
        }

        [Test]
        public void ChecksEveryAddition()
        {
            const long max = long.MaxValue;
            foreach (var gate in new[] {
                new Gate("X", 0, max, max, Empty, 1),
                new Gate("X", 0, max, 0, new long[] { 1, max - 1 }, 1),
                new Gate("X", 0, max, 0, Empty, max)
            })
                Assert.AreEqual(Outcome.InvalidInput, Choose(Bulk, 1, new[] { gate }).Status);
            Assert.AreEqual(max, Choose(Bulk, 1, new[] { new Gate("X", 0, max, 0, Empty, max - 1) }).FinishMinute);
        }
    }
}
