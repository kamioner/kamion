using System.Linq;
using NUnit.Framework;
using static Game.Gameplay.OrchardPressBatch;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: example IDs, masses and capacities.
    public class B3811Tests
    {
        private static readonly Lot[] Lots =
        {
            new Lot("z", "A"), new Lot("a", "A"), new Lot("Z", "a")
        };

        [Test]
        public void AdjacentLotsSplitAndReturningOwnerStartsFresh()
        {
            var input = new[] { new Delivery("z", 6), new Delivery("a", 17),
                new Delivery("Z", 2), new Delivery("z", 6) };
            var original = input.ToArray();
            var result = Plan(Feature.Pallets | Feature.Refrigeration, 10, Lots, input);
            Assert.AreEqual(Status.Success, result.Outcome);
            CollectionAssert.AreEqual(original, input);
            input[0] = default;
            var rows = result.Allocations.ToArray();
            CollectionAssert.AreEqual(new[] {
                (1L, "A", "z", 0, 6L), (1L, "A", "a", 1, 4L),
                (2L, "A", "a", 1, 10L), (3L, "A", "a", 1, 3L),
                (4L, "a", "Z", 2, 2L), (5L, "A", "z", 3, 6L)
            }, rows.Select(r => (r.BatchNumber, r.OwnerId, r.LotId, r.DeliveryIndex, r.Kg)));
            Assert.AreEqual(31L, rows.Sum(r => r.Kg));
            for (int i = 0; i < original.Length; i++)
                Assert.AreEqual(original[i].Kg, rows.Where(r => r.DeliveryIndex == i).Sum(r => r.Kg));
        }

        [Test]
        public void ExactFillAndRepeatedEvents()
        {
            var item = new Delivery("z", 5);
            var result = Plan(Feature.Pallets, 10, Lots, new[] { item, item, item });
            CollectionAssert.AreEqual(new long[] { 1, 1, 2 }, result.Allocations.Select(r => r.BatchNumber));
            Assert.AreEqual(15L, result.Allocations.Sum(r => r.Kg));
        }

        [Test]
        public void FitPrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Plan(null, 0, null, null).Outcome);
            Assert.AreEqual(Status.Unknown, Plan((Feature)9, 0, null, null).Outcome);
            var rejected = Plan(Feature.None, 0, null, null);
            Assert.AreEqual(Status.Incompatible, rejected.Outcome);
            Assert.IsFalse(rejected.Allocations.Any());
            Assert.AreEqual(Status.InvalidData, Plan(Feature.Pallets, 0, null, null).Outcome);
        }

        [Test]
        public void EmptyScheduleNeedsNoBatch()
        {
            var result = Plan(Feature.Pallets, 1, new Lot[0], new Delivery[0]);
            Assert.AreEqual(Status.Success, result.Outcome);
            Assert.IsFalse(result.Allocations.Any());
        }

        private static void Invalid(long capacity, Lot[] lots, params Delivery[] deliveries)
        {
            var result = Plan(Feature.Pallets, capacity, lots, deliveries);
            Assert.AreEqual(Status.InvalidData, result.Outcome);
            Assert.IsFalse(result.Allocations.Any());
        }

        [Test]
        public void InvalidDefinitionsAndDeliveriesAreAtomic()
        {
            Invalid(0, Lots);
            Invalid(-1, Lots);
            Invalid(1, null);
            Invalid(1, Lots, null);
            Invalid(1, new[] { default(Lot) });
            Invalid(1, new[] { new Lot(" ", "A") });
            Invalid(1, new[] { new Lot("z", "") });
            Invalid(1, new[] { Lots[0], new Lot("z", "B") });
            Invalid(1, Lots, new Delivery(null, 1));
            Invalid(1, Lots, new Delivery("z", 1), new Delivery("missing", 2));
            Invalid(1, Lots, new Delivery("a", 0));
            Invalid(1, Lots, new Delivery("a", -1));
        }

        [Test]
        public void MaximumMassAndOverflow()
        {
            var max = new Delivery("z", long.MaxValue);
            var result = Plan(Feature.Pallets, long.MaxValue, Lots, new[] { max });
            Assert.AreEqual(long.MaxValue, result.Allocations.Single().Kg);
            Assert.AreEqual(2L, Plan(Feature.Pallets, 1, Lots, new[] { max })
                .Allocations.Take(2).Last().BatchNumber);
            Invalid(1, Lots, max, new Delivery("Z", 1));
        }
    }
}
