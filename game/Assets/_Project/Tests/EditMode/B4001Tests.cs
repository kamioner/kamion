using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.NewsprintCutoff;

namespace Game.Tests
{
    // B-4001. Sample minutes and quantities are WORKING_VALUE.
    public sealed class B4001Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void InclusiveAcrossMidnightKeepsLatestAndReportsEveryLateId()
        {
            var input = new[]
            {
                new Correction("z", "B", 1441, 0),
                new Correction("b", "B", 1440, 12),
                new Correction("cancel", "C", 1439, 0),
                new Correction("a", "a", 1438, 7),
                new Correction("old", "B", 1439, long.MaxValue),
                new Correction("first", "C", 1437, 5),
                new Correction("Z", "D", 1450, 3)
            };
            var snapshot = (Correction[])input.Clone();
            var result = Evaluate(1440, input, Pallets | CargoFit.Feature.LooseBulk);
            Assert.AreEqual(Status.Calculated, result.State);
            Assert.AreEqual(19L, result.TotalCopies);
            Assert.AreEqual(2, result.Orders.Count);
            Assert.AreEqual("b", result.Orders[0].Id);
            Assert.AreEqual("a", result.Orders[1].Id);
            CollectionAssert.AreEqual(new[] { "Z", "z" }, result.LateIds);
            CollectionAssert.AreEqual(snapshot, input);
        }

        [Test]
        public void EqualStatesUseOrdinalIdInEitherOrder()
        {
            var x = new Correction("a", "P", 0, 4);
            var y = new Correction("Z", "P", 0, 4);
            foreach (var input in new[] { new[] { x, y }, new[] { y, x } })
            {
                var result = Evaluate(0, input, Pallets);
                Assert.AreEqual("Z", result.Orders[0].Id);
                Assert.AreEqual(4L, result.TotalCopies);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RejectsConflictsEvenWhenSupersededOrLate(int minute)
        {
            var input = new[] { new Correction("x", "P", minute, 1),
                new Correction("other", "P", 2, 1), new Correction("y", "P", minute, 0) };
            Assert.AreEqual(Status.InvalidInput, Evaluate(2, input, Pallets).State);
        }

        [TestCase(null, "P", 0, 1)]
        [TestCase(" ", "P", 0, 1)]
        [TestCase("x", "", 0, 1)]
        [TestCase("x", "P", -1, 1)]
        [TestCase("x", "P", 1, -1)]
        [TestCase("duplicate", "Q", 1, 2)]
        public void RejectsInvalidEvents(string id, string point, int minute, int copies)
        {
            var input = new[] { new Correction("duplicate", "P", 0, 1),
                new Correction(id, point, minute, copies) };
            Assert.AreEqual(Status.InvalidInput, Evaluate(0, input, Pallets).State);
        }

        [Test]
        public void ChecksVehicleBeforeInput()
        {
            Assert.AreEqual(Status.Unknown, Evaluate(-1, null, null).State);
            Assert.AreEqual(Status.Unknown, Evaluate(-1, null, (CargoFit.Feature)9).State);
            Assert.AreEqual(Status.Incompatible, Evaluate(-1, null, CargoFit.Feature.None).State);
            Assert.AreEqual(Status.InvalidInput, Evaluate(0, null, Pallets).State);
            Assert.AreEqual(Status.InvalidInput, Evaluate(-1, new Correction[0], Pallets).State);
        }

        [Test]
        public void EmptyAndCancelledEditionsHaveZeroCopies()
        {
            Assert.AreEqual(0L, Evaluate(0, new Correction[0], Pallets).TotalCopies);
            var input = new[] { new Correction("x", "P", 0, 1), new Correction("y", "P", 1, 0) };
            var result = Evaluate(1, input, Pallets);
            Assert.AreEqual(0L, result.TotalCopies);
            Assert.IsEmpty(result.Orders);
        }

        [Test]
        public void OverflowReturnsNoPartialPlan()
        {
            var max = new Correction("x", "P", long.MaxValue, long.MaxValue);
            Assert.AreEqual(long.MaxValue, Evaluate(long.MaxValue, new[] { max }, Pallets).TotalCopies);
            var result = Evaluate(long.MaxValue, new[] { max, new Correction("y", "Q", 0, 1) }, Pallets);
            Assert.AreEqual(Status.Overflow, result.State);
            Assert.IsNull(result.TotalCopies);
            Assert.IsEmpty(result.Orders);
        }
    }
}
