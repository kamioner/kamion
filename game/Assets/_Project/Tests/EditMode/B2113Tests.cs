using System;
using Game.Gameplay;
using NUnit.Framework;
using F = Game.Gameplay.CargoFit.Feature;
using Shift = Game.Gameplay.DockTransferShift;
using Op = Game.Gameplay.DockTransferShift.Operation;
using S = Game.Gameplay.DockTransferShift.Status;

namespace Game.Tests.EditMode
{
    public sealed class B2113Tests
    {
        // WORKING_VALUE: midnight at minute 1440.
        [Test]
        public void MidnightAndOrdinalOrder()
        {
            var ops = new[] {
                new Op("z", "a", 1430, 1445, 3),
                new Op("next", "A", 1441, 1500, 2),
                new Op("Z", "a", 1440, 1450, 2),
                new Op("end", "A", 1420, 1440, 1),
                new Op("b", "A", 1439, 1442, 4)
            };
            var result = Shift.Evaluate(F.Pallets, 1440, ops);
            Assert.AreEqual("z", ops[0].Id);
            Array.Reverse(ops);
            foreach (var r in new[] { result, Shift.Evaluate(F.Pallets, 1440, ops) })
            {
                Assert.AreEqual(S.Ready, r.State);
                Assert.AreEqual("end", string.Join(",", r.Completed));
                Assert.AreEqual("Z,b,z", string.Join(",", r.Active));
                Assert.AreEqual("next", string.Join(",", r.Pending));
                Assert.AreEqual(2, r.Crews.Count);
                Assert.AreEqual("A", r.Crews[0].Id);
                Assert.AreEqual(8L, r.Crews[0].RemainingWorkerMinutes);
                Assert.AreEqual("b", string.Join(",", r.Crews[0].ActiveIds));
                Assert.AreEqual("a", r.Crews[1].Id);
                Assert.AreEqual(35L, r.Crews[1].RemainingWorkerMinutes);
                Assert.AreEqual("Z,z", string.Join(",", r.Crews[1].ActiveIds));
            }
        }

        [Test]
        public void CargoGateAndIdleCrew()
        {
            var ops = new[] { new Op("x", "A", 0, 1, 1) };
            Assert.AreEqual(S.Unknown, Shift.Evaluate(null, 0, ops).State);
            Assert.AreEqual(S.Incompatible, Shift.Evaluate(F.None, 0, ops).State);
            Assert.AreEqual(S.Unknown, Shift.Evaluate((F)128, -1, null).State);
            var idle = Shift.Evaluate(F.Pallets, 1, ops).Crews[0];
            Assert.AreEqual(0L, idle.RemainingWorkerMinutes);
            Assert.AreEqual(0, idle.ActiveIds.Count);
            Assert.AreEqual(S.Ready, Shift.Evaluate(F.Pallets, 0, Array.Empty<Op>()).State);
        }

        [Test]
        public void RejectsInvalidAndOverflowWithoutPartialTotals()
        {
            var x = new Op("x", "A", 0, 1, long.MaxValue);
            Assert.AreEqual(S.InvalidInput, Shift.Evaluate(F.Pallets, 0, null).State);
            Assert.AreEqual(S.InvalidInput, Shift.Evaluate(F.Pallets, -1, new[] { x }).State);
            foreach (var bad in new[] { x, default(Op), new Op("y", " ", 0, 1, 1),
                new Op("y", "A", 1, 1, 1), new Op("y", "A", -1, 1, 1), new Op("y", "A", 0, 1, 0) })
                Assert.AreEqual(S.InvalidInput, Shift.Evaluate(F.Pallets, 0, new[] { x, bad }).State);
            Assert.AreEqual(long.MaxValue, Shift.Evaluate(F.Pallets, 0, new[] { x }).Crews[0].RemainingWorkerMinutes);
            foreach (var y in new[] { new Op("y", "A", 0, 1, 1), new Op("y", "B", 0, 2, long.MaxValue) })
            {
                var r = Shift.Evaluate(F.Pallets, 0, new[] { x, y });
                Assert.AreEqual(S.Overflow, r.State);
                Assert.AreEqual(0, r.Active.Count);
                Assert.AreEqual(0, r.Crews.Count);
            }
        }
    }
}
