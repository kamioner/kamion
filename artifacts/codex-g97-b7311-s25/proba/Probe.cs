using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetShuttle;

namespace Game.Tests.EditMode
{
    public class Probe { static int count; public static void Main() { var probe = new Probe(); probe.PreservesQueueAcrossWeightAndSlotBreaks(); System.Console.WriteLine("PASS PreservesQueueAcrossWeightAndSlotBreaks");
probe.ExactLimitAndOverflow(); System.Console.WriteLine("PASS ExactLimitAndOverflow");
probe.OverweightHasNoPartialPlan(); System.Console.WriteLine("PASS OverweightHasNoPartialPlan");
probe.EmptyQueueNeedsNoTrips(); System.Console.WriteLine("PASS EmptyQueueNeedsNoTrips");
probe.RejectsMalformedData(); System.Console.WriteLine("PASS RejectsMalformedData");
probe.MissingAndUnsupportedDeclarationsBlockPlanning(); System.Console.WriteLine("PASS MissingAndUnsupportedDeclarationsBlockPlanning");
probe.RepeatableAndIndependentOfInput(); System.Console.WriteLine("PASS RepeatableAndIndependentOfInput"); System.Console.WriteLine($"PASS {count} assertions"); }
        // WORKING_VALUE: synthetic masses in grams and slot counts.
        private const CargoFit.Feature Allowed = CargoFit.Feature.Pallets;


        public void PreservesQueueAcrossWeightAndSlotBreaks()
        {
            var queue = new[] { new Pallet("z", 7), new Pallet("a", 4),
                new Pallet("A", 1), new Pallet("b", 2) };
            var result = Plan(queue, 2, 10, Allowed | CargoFit.Feature.Refrigeration);
            count++; Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            count++; Assert.AreEqual(Outcome.Planned, result.Status);
            count++; Assert.AreEqual(new long[] { 7, 5, 2 }, result.Trips.Select(t => t.MassG));
            count++; Assert.AreEqual(new[] { "z", "a", "A", "b" },
                result.Trips.SelectMany(t => t.Pallets).Select(p => p.Id));
            count++; Assert.AreEqual(new[] { 1, 2, 1 }, result.Trips.Select(t => t.Pallets.Count));
        }


        public void ExactLimitAndOverflow()
        {
            var result = Plan(new[] { new Pallet("x", long.MaxValue - 1),
                new Pallet("y", 1), new Pallet("z", 1) }, int.MaxValue, long.MaxValue, Allowed);
            count++; Assert.AreEqual(new long[] { long.MaxValue, 1 }, result.Trips.Select(t => t.MassG));
            count++; Assert.AreEqual(2, result.Trips[0].Pallets.Count);
        }


        public void OverweightHasNoPartialPlan()
        {
            var heavy = new Pallet("x", 11);
            var single = Plan(new[] { heavy }, 1, 10, Allowed);
            count++; Assert.AreEqual(Outcome.Infeasible, single.Status);
            count++; Assert.IsNull(single.Trips);
            var late = Plan(new[] { new Pallet("a", 10), heavy }, 1, 10, Allowed);
            count++; Assert.AreEqual(Outcome.Infeasible, late.Status);
            count++; Assert.IsNull(late.Trips);
        }


        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(new Pallet[0], 1, 1, Allowed);
            count++; Assert.AreEqual(Outcome.Planned, result.Status);
            count++; Assert.IsEmpty(result.Trips);
        }


        public void RejectsMalformedData()
        {
            var valid = new[] { new Pallet("a", 1) };
            count++; Assert.AreEqual(Outcome.InvalidData, Plan(null, 1, 1, Allowed).Status);
            count++; Assert.AreEqual(Outcome.InvalidData, Plan(valid, 0, 1, Allowed).Status);
            count++; Assert.AreEqual(Outcome.InvalidData, Plan(valid, 1, -1, Allowed).Status);
            foreach (var bad in new[] { new Pallet(null, 1), new Pallet(" ", 1),
                new Pallet(" a", 1), new Pallet("b", 0), new Pallet("c", -1), valid[0] })
            {
                var result = Plan(new[] { new Pallet("a", 2), bad }, 1, 1, Allowed);
                count++; Assert.AreEqual(Outcome.InvalidData, result.Status);
                count++; Assert.IsNull(result.Trips);
            }
        }


        public void MissingAndUnsupportedDeclarationsBlockPlanning()
        {
            foreach (var declaration in new CargoFit.Feature?[] { null, (CargoFit.Feature)9,
                CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var result = Plan(new[] { new Pallet("x", 1) }, 1, 1, declaration);
                var expected = declaration == null || declaration == (CargoFit.Feature)9
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible;
                count++; Assert.AreEqual(expected, result.Fit);
                count++; Assert.IsNull(result.Status);
                count++; Assert.IsNull(result.Trips);
            }
        }


        public void RepeatableAndIndependentOfInput()
        {
            var queue = new[] { new Pallet("z", 3), new Pallet("a", 1) };
            var original = queue.ToArray();
            var first = Plan(queue, 1, 3, Allowed);
            var second = Plan(queue, 1, 3, Allowed);
            count++; Assert.AreEqual(original, queue);
            count++; Assert.AreEqual(first.Trips.Select(t => t.MassG), second.Trips.Select(t => t.MassG));
            queue[0] = default;
            count++; Assert.AreEqual(original, first.Trips.SelectMany(t => t.Pallets));
            count++; Assert.AreEqual(original, second.Trips.SelectMany(t => t.Pallets));
        }
    }
}
