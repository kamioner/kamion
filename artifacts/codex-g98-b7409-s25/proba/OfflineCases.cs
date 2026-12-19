using System;
using Game.Gameplay;

using static Game.Gameplay.BookRelayBranchSwap;
using F = Game.Gameplay.CargoFit.Feature;
using V = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all IDs and slot counts are synthetic.
    public class OfflineCases
    {
        private static readonly Crate[] Full = { new Crate("x", "Z", 2), new Crate("X", "A", 1) };
        private static readonly Crate[] Empty = Array.Empty<Crate>();
        private static readonly string[] None = Array.Empty<string>();

        
        public void FullSwapIsRepeatable()
        {
            var ids = new[] { "x" };
            var returns = new[] { new Crate("r", "Z", 2) };
            var stops = new[] { new Stop("Z", ids, returns), new Stop("A", new[] { "X" }, Empty) };
            var first = Evaluate(F.Pallets | F.LooseBulk, 3, Full, stops);
            Check.AreEqual(V.Compatible, first.Status);
            var result = first.Operation.Value;
            Check.IsTrue(result.Feasible);
            Check.AreEqual(3L, result.PeakSlots);
            Check.AreEqual(2L, result.FinalSlots);
            Check.IsNull(result.FirstOverflowStop);
            Check.AreEqual(result, Evaluate(F.Pallets, 3, Full, stops).Operation.Value);
            Check.AreEqual("x", Full[0].Id);
            Check.AreEqual("Z", stops[0].BranchId);
            Check.AreEqual("x", ids[0]);
            Check.AreEqual("r", returns[0].Id);
        }

        
        public void RepeatCannotFreeSlotsTwice()
        {
            var issue = new[] { "x" };
            var result = Evaluate(F.Pallets, 3, Full, new[] {
                new Stop("Z", issue, Empty),
                new Stop("Z", issue, new[] { new Crate("r", "Z", 3) })
            }).Operation.Value;
            Check.IsFalse(result.Feasible);
            Check.AreEqual(Failure.AlreadyIssued, result.FirstFailure);
            Check.AreEqual(1, result.FirstRepeatStop);
            Check.AreEqual(1, result.FirstOverflowStop);
            Check.AreEqual(4L, result.FinalSlots);
        }

        
        public void FirstOverflowPrecedesPeak()
        {
            var result = Evaluate(F.Pallets, 3, Full, new[] {
                new Stop("Z", None, new[] { new Crate("r", "Z", 1) }),
                new Stop("A", None, new[] { new Crate("s", "A", 2) }),
                new Stop("Z", new[] { "x" }, Empty)
            }).Operation.Value;
            Check.AreEqual(Failure.Capacity, result.FirstFailure);
            Check.AreEqual(0, result.FirstOverflowStop);
            Check.AreEqual(6L, result.PeakSlots);
            Check.AreEqual(4L, result.FinalSlots);
        }

        
        public void DepartureCounts()
        {
            var result = Evaluate(F.Pallets, 2, Full, Array.Empty<Stop>()).Operation.Value;
            Check.AreEqual(-1, result.FirstOverflowStop);
            Check.AreEqual(3L, result.PeakSlots);
            Check.IsFalse(result.Feasible);
            Check.AreEqual(0L, Evaluate(F.Pallets, 1, Empty, Array.Empty<Stop>()).Operation.Value.PeakSlots);
        }

        
        public void GatePrecedesManifest()
        {
            foreach (F? feature in new F?[] { null, (F)128, F.None, F.Refrigeration })
            {
                var response = Evaluate(feature, 0, null, null);
                Check.AreEqual(feature == F.None || feature == F.Refrigeration ? V.Incompatible : V.Unknown, response.Status);
                Check.IsNull(response.Operation);
            }
        }

        
        public void RejectsBadManifest()
        {
            var route = Array.Empty<Stop>();
            Check.Throws<ArgumentNullException>(() => Evaluate(F.Pallets, 1, null, route));
            Check.Throws<ArgumentNullException>(() => Evaluate(F.Pallets, 1, Full, null));
            Check.Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 0, Full, route));
            Check.Throws<ArgumentOutOfRangeException>(() => Evaluate(F.Pallets, 1, new[] { new Crate("q", "A", -1) }, route));
            Check.Throws<ArgumentException>(() => Evaluate(F.Pallets, 3, new[] { Full[0], Full[0] }, route));
            Check.Throws<ArgumentException>(() => Evaluate(F.Pallets, 3, new[] { new Crate(" ", "A", 1) }, route));
            foreach (var bad in new[] {
                new Stop(null, None, Empty), new Stop("Z", null, Empty), new Stop("Z", None, null),
                new Stop("Z", new[] { "missing" }, Empty), new Stop("Z", new[] { "X" }, Empty),
                new Stop("Z", new[] { "x" }, new[] { Full[0] }),
                new Stop("Z", None, new[] { new Crate("r", "A", 1) })
            })
                Check.Throws<ArgumentException>(() => Evaluate(F.Pallets, 3, Full, new[] { bad }));
        }

        
        public void CheckedSlotArithmetic()
        {
            var max = new[] { new Crate("m", "A", long.MaxValue) };
            var pickup = new[] { new Crate("r", "A", 1) };
            Check.Throws<OverflowException>(() => Evaluate(F.Pallets, long.MaxValue, new[] { max[0], pickup[0] }, Array.Empty<Stop>()));
            Check.Throws<OverflowException>(() => Evaluate(F.Pallets, long.MaxValue, max, new[] { new Stop("A", None, pickup) }));
            Check.IsTrue(Evaluate(F.Pallets, long.MaxValue, max, new[] { new Stop("A", new[] { "m" }, pickup) }).Operation.Value.Feasible);
        }
    }
}
