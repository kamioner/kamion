using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ApiarySample;

namespace Game.Tests.EditMode
{
    // All scenario inputs are WORKING_VALUE.
    public sealed class B4206Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;

        [Test]
        public void UnorderedSamplesUseInclusiveCutoffAndOrdinalIds()
        {
            var ids = new[] { "a", "Z" };
            var data = new[] {
                new Reading("a", 9, 201), new Reading("Z", 11, 900),
                new Reading("Z", 10, 200), new Reading("a", 1, 150),
                new Reading("Z", 3, 250), new Reading("Z", 10, 200)
            };
            var result = Evaluate(Pallets | CargoFit.Feature.Refrigeration, ids, data, 10, 200);
            Assert.AreEqual(Status.Accepted, result.Status);
            Assert.AreEqual(2, result.Drums.Count);
            var first = result.Drums[0];
            Assert.AreEqual("Z", first.DrumId);
            Assert.AreEqual(Decision.Accepted, first.Decision);
            Assert.AreEqual(10L, first.Minute);
            Assert.AreEqual(200, first.MoisturePermille);
            Assert.AreEqual(1, first.LateCount);
            Assert.AreEqual(Decision.AboveLimit, result.Drums[1].Decision);
            Assert.AreEqual("a", ids[0]);
            Assert.AreEqual(9L, data[0].Minute);
        }

        [Test]
        public void ConflictAndLateOnlyAreDistinctFromMissing()
        {
            var result = Evaluate(Pallets, new[] { "A", "B", "C" }, new[] {
                new Reading("A", 0, 1), new Reading("A", 0, 2), new Reading("A", 0, 1),
                new Reading("B", long.MaxValue, 0), new Reading("B", 1, 1000)
            }, 0, 500);
            Assert.AreEqual(Status.NoneAccepted, result.Status);
            Assert.AreEqual(Decision.Conflict, result.Drums[0].Decision);
            Assert.AreEqual(0L, result.Drums[0].Minute);
            Assert.AreEqual(null, result.Drums[0].MoisturePermille);
            Assert.AreEqual(Decision.Missing, result.Drums[1].Decision);
            Assert.AreEqual(2, result.Drums[1].LateCount);
            Assert.AreEqual(Decision.Missing, result.Drums[2].Decision);
            Assert.AreEqual(0, result.Drums[2].LateCount);
            Assert.AreEqual(null, result.Drums[2].Minute);
        }

        [Test]
        public void NewerReadingSupersedesConflictInEitherOrder()
        {
            var data = new[] { new Reading("A", 1, 0), new Reading("A", 1, 1),
                new Reading("A", long.MaxValue, 1000) };
            for (int i = 0; i < 2; i++)
            {
                var result = Evaluate(Pallets, new[] { "A" }, data, long.MaxValue, 1000);
                Assert.AreEqual(Status.Accepted, result.Status);
                Assert.AreEqual(1000, result.Drums[0].MoisturePermille);
                System.Array.Reverse(data);
            }
        }

        [Test]
        public void CargoGatePrecedesValidation()
        {
            Assert.AreEqual(Status.Unknown, Evaluate(null, null, null, -1, -1).Status);
            Assert.AreEqual(Status.Incompatible, Evaluate(CargoFit.Feature.None, null, null, -1, -1).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, null, null, -1, -1).Status);
        }

        [Test]
        public void InvalidInputIsNotAnEmptyReceipt()
        {
            var ids = new[] { "A" };
            var empty = new Reading[0];
            Assert.AreEqual(Status.NoneAccepted, Evaluate(Pallets, ids, empty, 0, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, ids, null, 0, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, null, empty, 0, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, new string[0], empty, 0, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, new[] { " " }, empty, 0, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, new[] { "A", "A" }, empty, 0, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, ids, empty, -1, 0).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, ids, empty, 0, -1).Status);
            Assert.AreEqual(Status.InvalidData, Evaluate(Pallets, ids, empty, 0, int.MaxValue).Status);
            foreach (var bad in new[] { default(Reading), new Reading("", 0, 0),
                new Reading("B", 0, 0), new Reading("A", -1, 0),
                new Reading("A", 0, -1), new Reading("A", 1, 1001) })
            {
                var result = Evaluate(Pallets, ids, new[] { new Reading("A", 0, 0), bad }, 0, 0);
                Assert.AreEqual(Status.InvalidData, result.Status);
                Assert.AreEqual(0, result.Drums.Count);
            }
        }
    }
}
