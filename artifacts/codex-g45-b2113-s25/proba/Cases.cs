using System;
using Game.Gameplay;

using F = Game.Gameplay.CargoFit.Feature;
using Shift = Game.Gameplay.DockTransferShift;
using Op = Game.Gameplay.DockTransferShift.Operation;
using S = Game.Gameplay.DockTransferShift.Status;

namespace Game.Tests.EditMode
{
    public sealed class B2113Tests
    {
        // WORKING_VALUE: midnight at minute 1440.
        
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
            Probe.Equal("z", ops[0].Id);
            Array.Reverse(ops);
            foreach (var r in new[] { result, Shift.Evaluate(F.Pallets, 1440, ops) })
            {
                Probe.Equal(S.Ready, r.State);
                Probe.Equal("end", string.Join(",", r.Completed));
                Probe.Equal("Z,b,z", string.Join(",", r.Active));
                Probe.Equal("next", string.Join(",", r.Pending));
                Probe.Equal(2, r.Crews.Count);
                Probe.Equal("A", r.Crews[0].Id);
                Probe.Equal(8L, r.Crews[0].RemainingWorkerMinutes);
                Probe.Equal("b", string.Join(",", r.Crews[0].ActiveIds));
                Probe.Equal("a", r.Crews[1].Id);
                Probe.Equal(35L, r.Crews[1].RemainingWorkerMinutes);
                Probe.Equal("Z,z", string.Join(",", r.Crews[1].ActiveIds));
            }
        }

        
        public void CargoGateAndIdleCrew()
        {
            var ops = new[] { new Op("x", "A", 0, 1, 1) };
            Probe.Equal(S.Unknown, Shift.Evaluate(null, 0, ops).State);
            Probe.Equal(S.Incompatible, Shift.Evaluate(F.None, 0, ops).State);
            Probe.Equal(S.Unknown, Shift.Evaluate((F)128, -1, null).State);
            var idle = Shift.Evaluate(F.Pallets, 1, ops).Crews[0];
            Probe.Equal(0L, idle.RemainingWorkerMinutes);
            Probe.Equal(0, idle.ActiveIds.Count);
            Probe.Equal(S.Ready, Shift.Evaluate(F.Pallets, 0, Array.Empty<Op>()).State);
        }

        
        public void RejectsInvalidAndOverflowWithoutPartialTotals()
        {
            var x = new Op("x", "A", 0, 1, long.MaxValue);
            Probe.Equal(S.InvalidInput, Shift.Evaluate(F.Pallets, 0, null).State);
            Probe.Equal(S.InvalidInput, Shift.Evaluate(F.Pallets, -1, new[] { x }).State);
            foreach (var bad in new[] { x, default(Op), new Op("y", " ", 0, 1, 1),
                new Op("y", "A", 1, 1, 1), new Op("y", "A", -1, 1, 1), new Op("y", "A", 0, 1, 0) })
                Probe.Equal(S.InvalidInput, Shift.Evaluate(F.Pallets, 0, new[] { x, bad }).State);
            Probe.Equal(long.MaxValue, Shift.Evaluate(F.Pallets, 0, new[] { x }).Crews[0].RemainingWorkerMinutes);
            foreach (var y in new[] { new Op("y", "A", 0, 1, 1), new Op("y", "B", 0, 2, long.MaxValue) })
            {
                var r = Shift.Evaluate(F.Pallets, 0, new[] { x, y });
                Probe.Equal(S.Overflow, r.State);
                Probe.Equal(0, r.Active.Count);
                Probe.Equal(0, r.Crews.Count);
            }
        }
    }
}

