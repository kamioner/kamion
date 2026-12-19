using System.Linq;
using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BalloonMeetShuttle;

namespace Game.Tests.EditMode
{
    public class B7311Tests
    {
        // WORKING_VALUE: synthetic masses in grams and slot counts.
        private const CargoFit.Feature Allowed = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesQueueAcrossWeightAndSlotBreaks()
        {
            var queue = new[] { new Pallet("z", 7), new Pallet("a", 4),
                new Pallet("A", 1), new Pallet("b", 2) };
            var result = Plan(queue, 2, 10, Allowed | CargoFit.Feature.Refrigeration);
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.AreEqual(new long[] { 7, 5, 2 }, result.Trips.Select(t => t.MassG));
            Assert.AreEqual(new[] { "z", "a", "A", "b" },
                result.Trips.SelectMany(t => t.Pallets).Select(p => p.Id));
            Assert.AreEqual(new[] { 1, 2, 1 }, result.Trips.Select(t => t.Pallets.Count));
        }

        [Test]
        public void ExactLimitAndOverflow()
        {
            var result = Plan(new[] { new Pallet("x", long.MaxValue - 1),
                new Pallet("y", 1), new Pallet("z", 1) }, int.MaxValue, long.MaxValue, Allowed);
            Assert.AreEqual(new long[] { long.MaxValue, 1 }, result.Trips.Select(t => t.MassG));
            Assert.AreEqual(2, result.Trips[0].Pallets.Count);
        }

        [Test]
        public void OverweightHasNoPartialPlan()
        {
            var heavy = new Pallet("x", 11);
            var single = Plan(new[] { heavy }, 1, 10, Allowed);
            Assert.AreEqual(Outcome.Infeasible, single.Status);
            Assert.IsNull(single.Trips);
            var late = Plan(new[] { new Pallet("a", 10), heavy }, 1, 10, Allowed);
            Assert.AreEqual(Outcome.Infeasible, late.Status);
            Assert.IsNull(late.Trips);
        }

        [Test]
        public void EmptyQueueNeedsNoTrips()
        {
            var result = Plan(new Pallet[0], 1, 1, Allowed);
            Assert.AreEqual(Outcome.Planned, result.Status);
            Assert.IsEmpty(result.Trips);
        }

        [Test]
        public void RejectsMalformedData()
        {
            var valid = new[] { new Pallet("a", 1) };
            Assert.AreEqual(Outcome.InvalidData, Plan(null, 1, 1, Allowed).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(valid, 0, 1, Allowed).Status);
            Assert.AreEqual(Outcome.InvalidData, Plan(valid, 1, -1, Allowed).Status);
            foreach (var bad in new[] { new Pallet(null, 1), new Pallet(" ", 1),
                new Pallet(" a", 1), new Pallet("b", 0), new Pallet("c", -1), valid[0] })
            {
                var result = Plan(new[] { new Pallet("a", 2), bad }, 1, 1, Allowed);
                Assert.AreEqual(Outcome.InvalidData, result.Status);
                Assert.IsNull(result.Trips);
            }
        }

        [Test]
        public void MissingAndUnsupportedDeclarationsBlockPlanning()
        {
            foreach (var declaration in new CargoFit.Feature?[] { null, (CargoFit.Feature)9,
                CargoFit.Feature.None, CargoFit.Feature.LooseBulk })
            {
                var result = Plan(new[] { new Pallet("x", 1) }, 1, 1, declaration);
                var expected = declaration == null || declaration == (CargoFit.Feature)9
                    ? CargoFit.Verdict.Unknown : CargoFit.Verdict.Incompatible;
                Assert.AreEqual(expected, result.Fit);
                Assert.IsNull(result.Status);
                Assert.IsNull(result.Trips);
            }
        }

        [Test]
        public void RepeatableAndIndependentOfInput()
        {
            var queue = new[] { new Pallet("z", 3), new Pallet("a", 1) };
            var original = queue.ToArray();
            var first = Plan(queue, 1, 3, Allowed);
            var second = Plan(queue, 1, 3, Allowed);
            Assert.AreEqual(original, queue);
            Assert.AreEqual(first.Trips.Select(t => t.MassG), second.Trips.Select(t => t.MassG));
            queue[0] = default;
            Assert.AreEqual(original, first.Trips.SelectMany(t => t.Pallets));
            Assert.AreEqual(original, second.Trips.SelectMany(t => t.Pallets));
        }
    }
}
