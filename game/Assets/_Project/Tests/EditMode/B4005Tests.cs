using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintBundles;

namespace Game.Tests
{
    // B-4005. Sample deliveries and capacities are WORKING_VALUE.
    public sealed class B4005Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void CombinesEventsOnlyWithinKioskAndPreservesInput()
        {
            var input = new[]
            {
                new Delivery("1", "a", 6),
                new Delivery("2", "Z", 8),
                new Delivery("3", "Z", 6)
            };
            var snapshot = (Delivery[])input.Clone();
            var result = Plan(Pallets | CargoFit.Feature.Refrigeration, 10, input);
            Assert.AreEqual(Status.Planned, result.Decision);
            Assert.AreEqual(2, result.Kiosks.Count);
            Assert.AreEqual("Z", result.Kiosks[0].Id);
            Assert.AreEqual(1, result.Kiosks[0].FullBundles);
            Assert.AreEqual(4, result.Kiosks[0].PartialCopies);
            Assert.AreEqual("a", result.Kiosks[1].Id);
            Assert.AreEqual(0, result.Kiosks[1].FullBundles);
            Assert.AreEqual(6, result.Kiosks[1].PartialCopies);
            Assert.AreEqual(3, result.TotalLabels);
            CollectionAssert.AreEqual(snapshot, input);
        }

        [Test]
        public void EmptyDeliveryNeedsNoLabels()
        {
            var result = Plan(Pallets, 10, System.Array.Empty<Delivery>());
            Assert.AreEqual(Status.Planned, result.Decision);
            Assert.IsEmpty(result.Kiosks);
            Assert.AreEqual(0, result.TotalLabels);
        }

        [TestCase(0L, 10L, 0L)]
        [TestCase(20L, 10L, 2L)]
        [TestCase(long.MaxValue, 1L, long.MaxValue)]
        public void ExactMultipleHasNoExtraLabel(long copies, long capacity, long full)
        {
            var result = Plan(Pallets, capacity, new[] { new Delivery("1", "A", copies) });
            Assert.AreEqual(Status.Planned, result.Decision);
            Assert.AreEqual(full, result.Kiosks[0].FullBundles);
            Assert.AreEqual(0, result.Kiosks[0].PartialCopies);
            Assert.AreEqual(full, result.TotalLabels);
        }

        private static void AssertBlocked(Status expected, Result result)
        {
            Assert.AreEqual(expected, result.Decision);
            Assert.IsEmpty(result.Kiosks);
            Assert.AreEqual(0, result.TotalLabels);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            AssertBlocked(Status.Unknown, Plan(null, 0, null));
            AssertBlocked(Status.Unknown, Plan((CargoFit.Feature)8, 0, null));
            AssertBlocked(Status.Incompatible, Plan(CargoFit.Feature.None, 0, null));
            AssertBlocked(Status.InvalidData, Plan(Pallets, 10, null));
        }

        [TestCase("", "A", 1, 10)]
        [TestCase("1", " ", 1, 10)]
        [TestCase("1", "A", -1, 10)]
        [TestCase("1", "A", 1, 0)]
        [TestCase("1", "A", 1, -1)]
        public void InvalidDelivery(string id, string kiosk, int copies, int capacity)
        {
            AssertBlocked(Status.InvalidData, Plan(Pallets, capacity, new[] { new Delivery(id, kiosk, copies) }));
        }

        [Test]
        public void DuplicateEventAcrossKiosksIsInvalid()
        {
            AssertBlocked(Status.InvalidData, Plan(Pallets, 10, new[]
            {
                new Delivery("1", "A", 1), new Delivery("1", "B", 2)
            }));
        }

        [TestCase("A", 10)]
        [TestCase("B", 1)]
        public void OverflowOfCopiesOrLabelsDiscardsWholePlan(string secondKiosk, int capacity)
        {
            AssertBlocked(Status.InvalidData, Plan(Pallets, capacity, new[]
            {
                new Delivery("1", "A", long.MaxValue), new Delivery("2", secondKiosk, 1)
            }));
        }
    }
}
