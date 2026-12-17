using System;
using System.Linq;
using Game.Gameplay;

using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;
using P = Game.Gameplay.DockTransferLift.Pallet;
using S = Game.Gameplay.DockTransferLift.Status;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample queues and limits.
    public class B2107Tests
    {
        static int assertions;
        static void Equal<T>(T expected, T actual)
        {
            if (!object.Equals(expected, actual)) throw new Exception($"{expected} != {actual}");
            assertions++;
        }

        static void Main()
        {
            var tests = new B2107Tests();
            tests.OnlyCompatibleCanPlan();
            tests.MaximalTripsKeepQueueOrder();
            tests.MaximumMassDoesNotWrap();
            tests.InvalidInputDiscardsPartialResults();
            Console.WriteLine($"PASS {assertions} assertions");
        }

        static void Check(F? declared, V fit, P[] queue, int count, long kg,
            S state, string expected = "", string blocked = null)
        {
            Equal(fit, CargoFit.Check(F.Pallets, declared).Status);
            var original = queue?.ToArray();
            for (int repeat = 0; repeat < 2; repeat++)
            {
                var result = DockTransferLift.Plan(declared, queue, count, kg);
                Equal(state, result.State);
                Equal(blocked, result.BlockedId);
                var actual = string.Join("/", result.Trips.Select(t =>
                    string.Join(",", t.Pallets.Select(p => p.Id)) + "=" + t.Kg));
                Equal(expected, actual);
                Equal(true, queue == null || original.SequenceEqual(queue));
                if (repeat == 0) Console.WriteLine($"{declared ?? (F?)null} {fit} -> {result.State} {actual} blocked={result.BlockedId}");
            }
        }

        
        public void OnlyCompatibleCanPlan()
        {
            var queue = new[] { new P("A", 4) };
            Check(null, V.Unknown, queue, 1, 4, S.Unknown);
            Check(F.None, V.Incompatible, queue, 1, 4, S.Incompatible);
            Check(F.Pallets, V.Compatible, queue, 1, 4, S.Complete, "A=4");
            Check((F)128, V.Unknown, null, 0, 0, S.Unknown);
        }

        
        public void MaximalTripsKeepQueueOrder()
        {
            var queue = new[] { new P("Z", 4), new P("a", 6), new P("A", 1), new P("B", 2) };
            Check(F.Pallets, V.Compatible, queue, 4, 10, S.Complete, "Z,a=10/A,B=3");
            Check(F.Pallets, V.Compatible, queue, 3, 20, S.Complete, "Z,a,A=11/B=2");
            Check(F.Pallets, V.Compatible, queue, 4, 5, S.Blocked, "Z=4", "a");
            Check(F.Pallets, V.Compatible, queue, 4, 3, S.Blocked, "", "Z");
            Check(F.Pallets, V.Compatible, Array.Empty<P>(), 1, 1, S.Complete);
        }

        
        public void MaximumMassDoesNotWrap()
        {
            Check(F.Pallets, V.Compatible, new[] { new P("X", long.MaxValue), new P("Y", 1) },
                int.MaxValue, long.MaxValue, S.Complete, "X=9223372036854775807/Y=1");
        }

        
        public void InvalidInputDiscardsPartialResults()
        {
            var p = new P("A", 1);
            Check(F.Pallets, V.Compatible, null, 1, 1, S.InvalidInput);
            Check(F.Pallets, V.Compatible, new[] { p }, 0, 1, S.InvalidInput);
            Check(F.Pallets, V.Compatible, new[] { p }, 1, -1, S.InvalidInput);
            Check(F.Pallets, V.Compatible, new[] { p, new P("B", 1), p }, 1, 1, S.InvalidInput);
            Check(F.Pallets, V.Compatible, new[] { new P(" ", 1) }, 1, 1, S.InvalidInput);
            Check(F.Pallets, V.Compatible, new[] { new P("X", 0) }, 1, 1, S.InvalidInput);
        }
    }
}

