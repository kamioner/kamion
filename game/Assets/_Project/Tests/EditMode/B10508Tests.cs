using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.JudoMatLift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: fictional tatami pallets and lift limits.
    public class B10508Tests
    {
        private const CargoFit.Feature Equipment = CargoFit.Feature.Pallets;

        [Test]
        public void MaximalTripsRespectSlotsThenMassAndPreserveOrder()
        {
            var queue = new[] { new Pallet("Z", 20), new Pallet("A", 30),
                new Pallet("a", 40), new Pallet("D", 70), new Pallet("B", 30) };
            var original = (Pallet[])queue.Clone();
            for (int run = 0; run < 2; run++)
            {
                var result = PlanTrips(Equipment, queue, 100, 2);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
                Assert.AreEqual(Outcome.Complete, result.Plan.Status);
                Assert.AreEqual(null, result.Plan.FirstImpossibleId);
                var trips = result.Plan.Batches;
                Assert.AreEqual(3, trips.Count);
                Assert.AreEqual("Z,A", string.Join(",", trips[0].PalletIds));
                Assert.AreEqual(50L, trips[0].MassG);
                Assert.AreEqual("a", string.Join(",", trips[1].PalletIds));
                Assert.AreEqual(40L, trips[1].MassG);
                Assert.AreEqual("D,B", string.Join(",", trips[2].PalletIds));
                Assert.AreEqual(100L, trips[2].MassG);
                for (int i = 0; i < queue.Length; i++)
                    Assert.AreEqual(original[i], queue[i]);
            }
        }

        [Test]
        public void SingleOverweightPalletBlocksEmptyLift()
        {
            var plan = PlanTrips(Equipment, new[] { new Pallet("X", 101) }, 100, 2).Plan;
            Assert.AreEqual(Outcome.Blocked, plan.Status);
            Assert.AreEqual("X", plan.FirstImpossibleId);
            Assert.AreEqual(0, plan.Batches.Count);
        }

        [Test]
        public void StopsAtFirstBlockEvenIfLaterPalletFits()
        {
            var queue = new[] { new Pallet("P", 1), new Pallet("Z", 101),
                new Pallet("B", 1), new Pallet("A", 102) };
            var plan = PlanTrips(Equipment, queue, 100, 2).Plan;
            Assert.AreEqual(Outcome.Blocked, plan.Status);
            Assert.AreEqual("Z", plan.FirstImpossibleId);
            Assert.AreEqual(1, plan.Batches.Count);
            Assert.AreEqual("P", string.Join(",", plan.Batches[0].PalletIds));
        }

        [Test]
        public void RejectsMalformedQueueEvenAfterBlockAndInvalidLimits()
        {
            var ok = new Pallet("P", 1);
            Invalid(null);
            Invalid(new[] { new Pallet(null, 1) });
            Invalid(new[] { new Pallet(" ", 1) });
            Invalid(new[] { ok, ok });
            Invalid(new[] { new Pallet("X", 101), new Pallet("Y", 0) });
            Invalid(new[] { new Pallet("P", -1) });
            Invalid(new[] { ok }, 0, 1);
            Invalid(new[] { ok }, 1, -1);
            Invalid(new[] { ok }, 1, 0);
        }

        private static void Invalid(Pallet[] queue, long capacity = 100, int slots = 2)
        {
            var plan = PlanTrips(Equipment, queue, capacity, slots).Plan;
            Assert.AreEqual(Outcome.InvalidData, plan.Status);
            Assert.AreEqual(0, plan.Batches.Count);
            Assert.AreEqual(null, plan.FirstImpossibleId);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = PlanTrips(null, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.AreEqual(null, unknown.Plan);
            var missing = PlanTrips(CargoFit.Feature.None, null, 0, 0);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.AreEqual(null, missing.Plan);
        }

        [Test]
        public void FullRangeMassDoesNotWrap()
        {
            var queue = new[] { new Pallet("X", long.MaxValue), new Pallet("Y", 1) };
            var plan = PlanTrips(Equipment, queue, long.MaxValue, int.MaxValue).Plan;
            Assert.AreEqual(Outcome.Complete, plan.Status);
            Assert.AreEqual(2, plan.Batches.Count);
            Assert.AreEqual(long.MaxValue, plan.Batches[0].MassG);
            Assert.AreEqual(1L, plan.Batches[1].MassG);
        }

        [Test]
        public void EmptyQueueNeedsNoTrip()
        {
            var plan = PlanTrips(Equipment, new Pallet[0], 1, 1).Plan;
            Assert.AreEqual(Outcome.Complete, plan.Status);
            Assert.AreEqual(0, plan.Batches.Count);
        }
    }
}
