using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.StageFreightLane;

namespace Game.Tests
{
    // WORKING_VALUE: synthetic routes and pallet IDs.
    public sealed class B4305Tests
    {
        private const CargoFit.Feature Fits = CargoFit.Feature.Pallets;

        private static Lane Row(string id, params Pallet[] pallets) => new Lane(id, pallets);

        private static void Expect(Result result, Outcome status, string lane = null,
            string blocker = null, string blocked = null)
        {
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(lane, result.LaneId);
            Assert.AreEqual(blocker, result.BlockingId);
            Assert.AreEqual(blocked, result.BlockedId);
        }

        [Test]
        public void FirstBlockerCanBeNonAdjacent()
        {
            var pallets = new[] { new Pallet("P", 0), new Pallet("B", 3), new Pallet("C", 4),
                new Pallet("D", 2), new Pallet("A", 1) };
            Expect(Check(Fits | CargoFit.Feature.Refrigeration, new[] { Row("L", pallets) }),
                Outcome.Blocked, "L", "B", "D");
            Assert.AreEqual("B", pallets[1].Id);
            Assert.AreEqual(2, pallets[3].StopIndex);
        }

        [Test]
        public void EqualStopsAreClear()
        {
            Expect(Check(Fits, new[] { Row("L", new Pallet("A", 2), new Pallet("B", 2)) }), Outcome.Clear);
        }

        [Test]
        public void IndependentRowsAreClear()
        {
            Expect(Check(Fits, new[] { Row("L", new Pallet("A", 4)),
                Row("R", new Pallet("B", 0), new Pallet("C", 1)) }), Outcome.Clear);
        }

        [Test]
        public void EmptyLoadIsClear()
        {
            Expect(Check(Fits, new Lane[0]), Outcome.Clear);
            Expect(Check(Fits, new[] { Row("L") }), Outcome.Clear);
        }

        [Test]
        public void DepthBeforeOrdinalIdRegardlessOfLaneOrder()
        {
            var deep = Row("A", new Pallet("P", 0), new Pallet("A", 2), new Pallet("Q", 1));
            var left = Row("B", new Pallet("a", 3), new Pallet("D", 0));
            var right = Row("C", new Pallet("Z", int.MaxValue), new Pallet("E", 0));
            Expect(Check(Fits, new[] { deep, left, right }), Outcome.Blocked, "C", "Z", "E");
            Expect(Check(Fits, new[] { right, left, deep }), Outcome.Blocked, "C", "Z", "E");
        }

        [Test]
        public void FitGatesPrecedeValidation()
        {
            Expect(Check(null, null), Outcome.Unknown);
            Expect(Check((CargoFit.Feature)int.MaxValue, null), Outcome.Unknown);
            Expect(Check(CargoFit.Feature.None, null), Outcome.Incompatible);
            Expect(Check(Fits, null), Outcome.InvalidData);
        }

        [Test]
        public void InvalidDefinitions()
        {
            Expect(Check(Fits, new[] { Row(" ") }), Outcome.InvalidData);
            Expect(Check(Fits, new[] { Row("L"), Row("L") }), Outcome.InvalidData);
            Expect(Check(Fits, new[] { new Lane("L", null) }), Outcome.InvalidData);
            Expect(Check(Fits, new[] { Row("L", default(Pallet)) }), Outcome.InvalidData);
            Expect(Check(Fits, new[] { Row("L", new Pallet(" ", 0)) }), Outcome.InvalidData);
            Expect(Check(Fits, new[] { Row("L", new Pallet("P", int.MinValue)) }), Outcome.InvalidData);
        }

        [Test]
        public void DuplicateAfterConflictInvalidatesLoad()
        {
            Expect(Check(Fits, new[] { Row("L", new Pallet("B", 3), new Pallet("A", 1)),
                Row("R", new Pallet("B", 0)) }), Outcome.InvalidData);
        }
    }
}
