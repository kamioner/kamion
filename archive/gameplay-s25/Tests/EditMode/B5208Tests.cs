using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.ChessRounds;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic rounds, minutes and pool sizes.
    public class B5208Tests
    {
        [Test]
        public void PackingEndsExactlyAtNextIssueAcrossMidnight()
        {
            var result = Check(Feature.Pallets | Feature.LooseBulk, 5, new[]
            {
                new Round("B", 1442, 1450, 0, 5),
                new Round("A", 1430, 1439, 3, 5)
            });
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Verdict);
            Assert.AreEqual(Status.Feasible, result.Plan.State);
            Assert.AreEqual(5L, result.Plan.PeakBoards);
            Assert.IsNull(result.Plan.FirstShortage);
        }

        [Test]
        public void OneMinuteOverlapAndOrdinalTieAreRepeatable()
        {
            var rounds = new[]
            {
                new Round("a", 1441, 1450, 0, 3),
                new Round("A", 1430, 1439, 3, 5),
                new Round("Z", 1441, 1443, 0, 2)
            };
            var original = (Round[])rounds.Clone();
            for (int i = 0; i < 2; i++)
            {
                var plan = Check(Feature.Pallets, 5, rounds).Plan;
                Assert.AreEqual(Status.Shortage, plan.State);
                Assert.AreEqual((1441L, "Z", 2L), plan.FirstShortage.Value);
                Assert.AreEqual(10L, plan.PeakBoards);
                CollectionAssert.AreEqual(original, rounds);
            }
        }

        [Test]
        public void EmptyAndExhaustedPool()
        {
            var empty = Check(Feature.Pallets, 0, new Round[0]).Plan;
            Assert.AreEqual(Status.Feasible, empty.State);
            Assert.AreEqual(0L, empty.PeakBoards);
            var plan = Check(Feature.Pallets, 0, new[] { new Round("R", 0, 1, 0, 1) }).Plan;
            Assert.AreEqual((0L, "R", 1L), plan.FirstShortage.Value);
        }

        [Test]
        public void CargoPrecedesValidation()
        {
            foreach (Feature? declared in new Feature?[] { null, (Feature)8, Feature.None })
            {
                var result = Check(declared, -1, null);
                var expected = declared == Feature.None ? CargoFit.Verdict.Incompatible : CargoFit.Verdict.Unknown;
                Assert.AreEqual(expected, result.Verdict);
                Assert.IsNull(result.Plan);
            }
        }

        [Test]
        public void RejectsMalformedInputs()
        {
            var r = new Round("R", 0, 1, 0, 1);
            Assert.AreEqual(Status.InvalidData, Check(Feature.Pallets, -1, new[] { r }).Plan.State);
            Assert.AreEqual(Status.InvalidData, Check(Feature.Pallets, 1, null).Plan.State);
            foreach (var bad in new[]
            {
                new Round(null, 1, 2, 0, 1), new Round(" ", 1, 2, 0, 1),
                new Round("R", 1, 2, 0, 1), new Round("S", -1, 2, 0, 1),
                new Round("S", 2, 2, 0, 1), new Round("S", 3, 2, 0, 1),
                new Round("S", 1, 2, -1, 1), new Round("S", 1, 2, 0, 0),
                new Round("S", 1, 2, 0, -1), new Round("S", 1, long.MaxValue, 1, 1)
            })
                Assert.AreEqual(Status.InvalidData, Check(Feature.Pallets, 1, new[] { r, bad }).Plan.State);
        }

        [Test]
        public void RejectsOverflowButAllowsReuseAtLimit()
        {
            var r = new Round("R", 0, 2, 0, long.MaxValue);
            var overlap = new Round("S", 1, 3, 0, 1);
            var touch = new Round("S", 2, long.MaxValue - 1, 1, 1);
            Assert.AreEqual(Status.InvalidData, Check(Feature.Pallets, 1, new[] { r, overlap }).Plan.State);
            Assert.AreEqual(Status.Feasible, Check(Feature.Pallets, long.MaxValue, new[] { r, touch }).Plan.State);
        }
    }
}
