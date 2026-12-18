using System;
using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ParquetLift;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all sample weights (g), capacities and identifiers.
    public class B4908Tests
    {
        private const CargoFit.Feature Accepted = CargoFit.Feature.Pallets;

        private static void NoPlan(Result result, Status expected, string id = null)
        {
            Assert.AreEqual(expected, result.Outcome);
            Assert.AreEqual(0, result.Trips.Count);
            Assert.AreEqual(id, result.ImpossiblePalletId);
        }

        [Test]
        public void BothLimitsPreserveOrderAndRepeatExactly()
        {
            var input = new[] { new Pallet("Z", 7), new Pallet("a", 4), new Pallet("A", 2),
                new Pallet("B", 2), new Pallet("C", 8) };
            var original = (Pallet[])input.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Plan(Accepted | CargoFit.Feature.Refrigeration, input, 10, 2);
                Assert.AreEqual(Status.Planned, result.Outcome);
                Assert.IsNull(result.ImpossiblePalletId);
                Assert.AreEqual(3, result.Trips.Count);
                CollectionAssert.AreEqual(new[] { "Z" }, result.Trips[0].PalletIds);
                CollectionAssert.AreEqual(new[] { "a", "A" }, result.Trips[1].PalletIds);
                CollectionAssert.AreEqual(new[] { "B", "C" }, result.Trips[2].PalletIds);
                Assert.AreEqual(7L, result.Trips[0].GrossGrams);
                Assert.AreEqual(6L, result.Trips[1].GrossGrams);
                Assert.AreEqual(10L, result.Trips[2].GrossGrams);
                CollectionAssert.AreEqual(original, input);
            }
        }

        [Test]
        public void ExactSingleLimit()
        {
            var result = Plan(Accepted, new[] { new Pallet("P", 10) }, 10, 1);
            Assert.AreEqual(Status.Planned, result.Outcome);
            Assert.AreEqual(1, result.Trips.Count);
            Assert.AreEqual(10L, result.Trips[0].GrossGrams);
        }

        [Test]
        public void SingleOverweight()
        {
            NoPlan(Plan(Accepted, new[] { new Pallet("P", 11) }, 10, 1), Status.Infeasible, "P");
        }

        [Test]
        public void FirstImpossibleInInputOrderWithoutPartialPlan()
        {
            var input = new[] { new Pallet("P", 1), new Pallet("Z", 11), new Pallet("A", 12) };
            NoPlan(Plan(Accepted, input, 10, 1), Status.Infeasible, "Z");
        }

        [Test]
        public void CheckDeclarationBeforeManifest()
        {
            NoPlan(Plan(null, null, 0, 0), Status.Unknown);
            NoPlan(Plan((CargoFit.Feature)8 | Accepted, null, 0, 0), Status.Unknown);
            NoPlan(Plan(CargoFit.Feature.None, null, 0, 0), Status.Incompatible);
        }

        [Test]
        public void InvalidManifest()
        {
            NoPlan(Plan(Accepted, null, 1, 1), Status.InvalidData);
            foreach (var p in new[] { new Pallet(null, 1), new Pallet(" ", 1),
                new Pallet("A", 0), new Pallet("A", -1) })
                NoPlan(Plan(Accepted, new[] { p }, 1, 1), Status.InvalidData);
            var duplicate = new[] { new Pallet("A", 2), new Pallet("A", 1) };
            NoPlan(Plan(Accepted, duplicate, 1, 1), Status.InvalidData);
        }

        [Test]
        public void InvalidLimits()
        {
            foreach (int limit in new[] { 0, -1 })
            {
                NoPlan(Plan(Accepted, Array.Empty<Pallet>(), limit, 1), Status.InvalidData);
                NoPlan(Plan(Accepted, Array.Empty<Pallet>(), 1, limit), Status.InvalidData);
            }
        }

        [Test]
        public void EmptyDelivery()
        {
            var result = Plan(Accepted, Array.Empty<Pallet>(), 1, 1);
            Assert.AreEqual(Status.Planned, result.Outcome);
            Assert.AreEqual(0, result.Trips.Count);
        }

        [Test]
        public void SplitWithoutOverflow()
        {
            var input = new[] { new Pallet("A", long.MaxValue - 1), new Pallet("B", 1), new Pallet("C", 1) };
            var result = Plan(Accepted, input, long.MaxValue, int.MaxValue);
            Assert.AreEqual(2, result.Trips.Count);
            Assert.AreEqual(long.MaxValue, result.Trips[0].GrossGrams);
            Assert.AreEqual(1L, result.Trips[1].GrossGrams);
        }
    }
}
