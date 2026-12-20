using System;
using Game.Gameplay;
using NUnit.Framework;
using Lift = Game.Gameplay.PetanqueCanopyLiftBatches;

namespace Game.Tests.EditMode
{
    // All scenario values are WORKING_VALUE.
    public class B10408Tests
    {
        private const CargoFit.Feature Ready = CargoFit.Feature.Pallets;

        [Test]
        public void PreservesQueueAndRepeatsMaximalBatches()
        {
            var queue = new[] { ("Z", 6L), ("A", 5L), ("a", 5L), ("C", 2L), ("D", 1L), ("B", 3L) };
            var original = queue.Clone();
            var plan = Lift.Plan(Ready, 10, 2, queue);
            Assert.AreEqual(CargoFit.Verdict.Compatible, plan.Verdict);
            Assert.IsNull(plan.BlockedId);
            Assert.AreEqual(4, plan.Batches.Count);
            var expected = new[] { (0, 1, 6L), (1, 2, 10L), (3, 2, 3L), (5, 1, 3L) };
            for (int i = 0; i < expected.Length; i++)
            {
                var batch = plan.Batches[i];
                Assert.AreEqual(expected[i], (batch.Start, batch.Count, batch.MassG));
            }
            Assert.AreEqual(plan.Batches, Lift.Plan(Ready, 10, 2, queue).Batches);
            Assert.AreEqual(original, queue);
        }

        [Test]
        public void TooHeavyForEmptyLift()
        {
            var plan = Lift.Plan(Ready, 10, 1, new[] { ("Z", 11L) });
            Assert.AreEqual("Z", plan.BlockedId);
            Assert.AreEqual(0, plan.Batches.Count);
        }

        [Test]
        public void StopsAtFirstObstruction()
        {
            var plan = Lift.Plan(Ready, 10, 3, new[] { ("B", 4L), ("Z", 12L), ("A", 11L), ("C", 1L) });
            Assert.AreEqual("Z", plan.BlockedId);
            Assert.AreEqual(1, plan.Batches.Count);
            Assert.AreEqual(4L, plan.Batches[0].MassG);
        }

        [Test]
        public void AvoidsOverflow()
        {
            var plan = Lift.Plan(Ready, long.MaxValue, 2, new[] { ("A", long.MaxValue), ("B", 1L) });
            Assert.AreEqual(2, plan.Batches.Count);
            Assert.AreEqual(long.MaxValue, plan.Batches[0].MassG);
            Assert.AreEqual(1L, plan.Batches[1].MassG);
        }

        [Test]
        public void EmptyQueue()
        {
            var plan = Lift.Plan(Ready, 1, 1, Array.Empty<(string, long)>());
            Assert.AreEqual(0, plan.Batches.Count);
            Assert.IsNull(plan.BlockedId);
        }

        [Test]
        public void ChecksEquipmentFirst()
        {
            var unknown = Lift.Plan(null, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Verdict);
            Assert.IsNull(unknown.Batches);
            Assert.IsNull(unknown.BlockedId);
            var missing = Lift.Plan(CargoFit.Feature.None, 0, 0, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, missing.Verdict);
            Assert.IsNull(missing.Batches);
            Assert.IsNull(missing.BlockedId);
        }

        [Test]
        public void RejectsMalformedDataEvenAfterObstruction()
        {
            var queue = new[] { ("X", 1L) };
            Assert.Throws<ArgumentNullException>(() => Lift.Plan(Ready, 1, 1, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Lift.Plan(Ready, 0, 1, queue));
            Assert.Throws<ArgumentOutOfRangeException>(() => Lift.Plan(Ready, 1, -1, queue));
            Assert.Throws<ArgumentOutOfRangeException>(() => Lift.Plan(Ready, 1, 1, new[] { ("A", 0L) }));
            Assert.Throws<ArgumentException>(() => Lift.Plan(Ready, 1, 1, new[] { (" ", 1L) }));
            Assert.Throws<ArgumentException>(() => Lift.Plan(Ready, 1, 1, new[] { ("A", 2L), ("A", 1L) }));
        }
    }
}
