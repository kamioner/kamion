using System;
using NUnit.Framework;
using Game.Gameplay;
using Feature = Game.Gameplay.CargoFit.Feature;
using static Game.Gameplay.IceCreamWashQueue;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: all scenario data.
    public class B3115Tests
    {
        const Feature Both = Feature.Pallets | Feature.Refrigeration;

        [Test]
        public void ChecksDeclarationBeforeReadingInputs()
        {
            void Check(Feature? declared, CargoFit.Verdict verdict, Status state)
            {
                Assert.AreEqual(verdict, CargoFit.Check(Both, declared).Status);
                var result = Plan(declared, null, null, -1);
                Assert.AreEqual(state, result.State);
                Assert.AreEqual(0, result.Schedule.Count);
                Assert.AreEqual(0, result.LateBatchIds.Count);
            }

            Check(null, CargoFit.Verdict.Unknown, Status.Unknown);
            Check(Feature.None, CargoFit.Verdict.Incompatible, Status.Incompatible);
            Check(Feature.Pallets, CargoFit.Verdict.Incompatible, Status.Incompatible);
            Check(Feature.Refrigeration, CargoFit.Verdict.Incompatible, Status.Incompatible);
            Check(Both, CargoFit.Verdict.Compatible, Status.InvalidInput);
        }

        [Test]
        public void OrdersReturnsAndAcceptsFinishAtDeparture()
        {
            var batches = new[] { ("C", 6L, 3L), ("a", 5L, 2L), ("Z", 5L, 4L), ("D", 10L, 1L) };
            var bays = new[] { ("b", 1L), ("A", 4L) };
            var result = Plan(Both, batches, bays, 9);
            Assert.AreEqual(Status.Scheduled, result.State);
            Assert.AreEqual(4, result.Schedule.Count);
            Assert.AreEqual(("Z", "A", 5L, 9L), result.Schedule[0]);
            Assert.AreEqual(("a", "b", 5L, 7L), result.Schedule[1]);
            Assert.AreEqual(("C", "b", 7L, 10L), result.Schedule[2]);
            Assert.AreEqual(("D", "A", 10L, 11L), result.Schedule[3]);
            Assert.AreEqual(2, result.LateBatchIds.Count);
            Assert.AreEqual("C", result.LateBatchIds[0]);
            Assert.AreEqual("D", result.LateBatchIds[1]);
            Assert.AreEqual(("C", 6L, 3L), batches[0]);
            Assert.AreEqual(("b", 1L), bays[0]);
        }

        [Test]
        public void WaitsForInitialAvailabilityAndDistinguishesMissingStation()
        {
            var batch = new[] { ("X", 1L, 0L) };
            var result = Plan(Both, batch, new[] { ("A", 8L), ("B", 7L) }, 7);
            Assert.AreEqual(("X", "B", 7L, 7L), result.Schedule[0]);
            Assert.AreEqual(0, result.LateBatchIds.Count);
            var none = Array.Empty<(string, long)>();
            Assert.AreEqual(Status.NoSolution, Plan(Both, batch, none, 7).State);
            Assert.AreEqual(Status.Scheduled, Plan(Both, Array.Empty<(string, long, long)>(), none, 7).State);
        }

        [Test]
        public void RejectsBadDataWithoutPartialSchedule()
        {
            var bays = new[] { ("A", 0L) };
            var batch = new[] { ("X", 1L, 2L) };
            Assert.AreEqual(Status.InvalidInput, Plan(Both, batch, bays, -1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, batch, new[] { ("", 0L) }, 1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, batch, new[] { ("A", -1L) }, 1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, batch, new[] { bays[0], bays[0] }, 1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, new[] { batch[0], batch[0] }, bays, 1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, new[] { (" ", 0L, 1L) }, bays, 1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, new[] { ("X", 0L, -1L) }, bays, 1).State);
            Assert.AreEqual(Status.InvalidInput, Plan(Both, new[] { ("X", -1L, 1L) }, bays, 1).State);
            var overflow = Plan(Both, new[] { batch[0], ("Y", 2L, long.MaxValue) }, bays, 1);
            Assert.AreEqual(Status.InvalidInput, overflow.State);
            Assert.AreEqual(0, overflow.Schedule.Count);
            Assert.AreEqual(0, overflow.LateBatchIds.Count);
        }
    }
}
