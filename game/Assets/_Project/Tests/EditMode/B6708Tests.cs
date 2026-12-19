using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.BowlingLiftTrips;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic pallet masses, capacities and durations.
    public class B6708Tests
    {
        private const CargoFit.Feature Fits = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesQueueAndTakesMaximalPrefixesOnEveryRun()
        {
            var queue = new[] { new Pallet("z", 6), new Pallet("A", 5),
                new Pallet("a", 4), new Pallet("b", 1), new Pallet("c", 9) };
            for (int run = 0; run < 2; run++)
            {
                var result = Plan(Fits | CargoFit.Feature.Refrigeration, queue, 10, 2, 5, 3);
                Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
                Assert.AreEqual(Status.Completed, result.State);
                Assert.AreEqual(21L, result.TotalMinutes);
                Assert.AreEqual(3, result.Trips.Count);
                Assert.AreEqual("z", string.Join(",", result.Trips[0].PalletIds));
                Assert.AreEqual("A,a", string.Join(",", result.Trips[1].PalletIds));
                Assert.AreEqual("b,c", string.Join(",", result.Trips[2].PalletIds));
                Assert.AreEqual(6L, result.Trips[0].MassG);
                Assert.AreEqual(9L, result.Trips[1].MassG);
                Assert.AreEqual(10L, result.Trips[2].MassG);
                Assert.AreEqual("z", queue[0].Id);
                Assert.AreEqual(6L, queue[0].MassG);
            }
            queue[0] = default;
            // A fresh input is validated independently.
            Assert.AreEqual(Status.InvalidData, Plan(Fits, queue, 10, 2, 5, 3).State);
        }

        [Test]
        public void EmptyQueueCostsNothing()
        {
            var result = Plan(Fits, new Pallet[0], 10, 1, 5, 3);
            Assert.AreEqual(Status.Completed, result.State);
            Assert.AreEqual(0, result.Trips.Count);
            Assert.AreEqual(0L, result.TotalMinutes);
        }

        [Test]
        public void ExactLimitNeedsNoReturn()
        {
            var queue = new[] { new Pallet("x", 10) };
            var result = Plan(Fits, queue, 10, 1, long.MaxValue, long.MaxValue);
            queue[0] = default;
            Assert.AreEqual(long.MaxValue, result.TotalMinutes);
            Assert.AreEqual("x", result.Trips[0].PalletIds[0]);
        }

        [Test]
        public void OverweightHasNoPartialPlan()
        {
            var queue = new[] { new Pallet("x", 1), new Pallet("y", 11) };
            var result = Plan(Fits, queue, 10, 1, 5, 3);
            Assert.AreEqual(Status.Overweight, result.State);
            Assert.AreEqual(null, result.Trips);
            Assert.AreEqual(null, result.TotalMinutes);
        }

        [Test]
        public void InvalidQueueTakesPrecedenceOverOverweight()
        {
            var x = new Pallet("x", 11);
            Invalid(null);
            Invalid(new[] { default(Pallet) });
            Invalid(new[] { new Pallet(" ", 1) });
            Invalid(new[] { new Pallet("x", 0) });
            Invalid(new[] { new Pallet("x", -1) });
            Invalid(new[] { x, new Pallet("x", 1) });
        }

        private static void Invalid(Pallet[] queue, long capacity = 10, int places = 2,
            long loaded = 5, long back = 3)
        {
            var result = Plan(Fits, queue, capacity, places, loaded, back);
            Assert.AreEqual(Status.InvalidData, result.State);
            Assert.AreEqual(null, result.Trips);
            Assert.AreEqual(null, result.TotalMinutes);
        }

        [Test]
        public void RejectsInvalidLiftAndDurations()
        {
            var queue = new[] { new Pallet("x", 1) };
            Invalid(queue, capacity: 0);
            Invalid(queue, places: 0);
            Invalid(queue, loaded: 0);
            Invalid(queue, back: -1);
        }

        [Test]
        public void SeparatesMassesWithoutWrappingAndChecksBothTimeAdditions()
        {
            var queue = new[] { new Pallet("x", long.MaxValue), new Pallet("y", 1) };
            var result = Plan(Fits, queue, long.MaxValue, 2, 1, 0);
            Assert.AreEqual(2, result.Trips.Count);
            Assert.AreEqual(2L, result.TotalMinutes);
            Invalid(queue, long.MaxValue, loaded: long.MaxValue, back: 0);
            Invalid(queue, long.MaxValue, loaded: 1, back: long.MaxValue);
        }

        [Test]
        public void UnknownDeclarationsBlockOperation()
        {
            Blocked(null, CargoFit.Verdict.Unknown);
            Blocked((CargoFit.Feature)9, CargoFit.Verdict.Unknown);
        }

        [Test]
        public void MissingPalletFeatureBlocksOperation()
        {
            Blocked(CargoFit.Feature.None, CargoFit.Verdict.Incompatible);
            Blocked(CargoFit.Feature.LooseBulk, CargoFit.Verdict.Incompatible);
        }

        private static void Blocked(CargoFit.Feature? declared, CargoFit.Verdict verdict)
        {
            var result = Plan(declared, new[] { new Pallet("x", 1) }, 10, 2, 5, 3);
            Assert.AreEqual(verdict, result.Fit);
            Assert.AreEqual(Status.BlockedByCargoFit, result.State);
            Assert.AreEqual(null, result.Trips);
            Assert.AreEqual(null, result.TotalMinutes);
        }
    }
}
