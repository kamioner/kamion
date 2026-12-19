using NUnit.Framework;
using static Game.Gameplay.BowlingStopAccess;
using Feature = Game.Gameplay.CargoFit.Feature;
using Verdict = Game.Gameplay.CargoFit.Verdict;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic routes and pallet IDs.
    public class B6710Tests
    {
        private static readonly string[] Route = { "Z", "B", "A", "C" };

        private static void Expect(Result result, Verdict fit, Outcome? status,
            string stop = null, string obstacle = null)
        {
            Assert.AreEqual(fit, result.Fit);
            Assert.AreEqual(status, result.Status);
            Assert.AreEqual(stop, result.StopId);
            Assert.AreEqual(obstacle, result.ObstacleId);
        }

        [Test]
        public void UnloadsAcrossStacksAndSkipsEmptyStop()
        {
            var stacks = new[]
            {
                new[] { new Pallet("p", "Z"), new Pallet("P", "Z"), new Pallet("b", "B") },
                new[] { new Pallet("q", "Z"), new Pallet("c", "C") },
                new Pallet[0]
            };
            Expect(Check(Feature.Pallets | Feature.Refrigeration, Route, stacks),
                Verdict.Compatible, Outcome.Clear);
        }

        [Test]
        public void FirstStopInRouteWinsEvenWhenLaterObstacleHasSmallerId()
        {
            var stacks = new[]
            {
                new[] { new Pallet("1", "C"), new Pallet("2", "A") },
                new[] { new Pallet("3", "Z"), new Pallet("4", "B"), new Pallet("9", "C"),
                    new Pallet("5", "A"), new Pallet("6", "B") }
            };
            var snapshot = (Pallet[])stacks[1].Clone();
            for (int i = 0; i < 2; i++)
                Expect(Check(Feature.Pallets, Route, stacks), Verdict.Compatible, Outcome.Blocked, "B", "9");
            CollectionAssert.AreEqual(snapshot, stacks[1]);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OrdinalTieUsesOnlyExposedObstacles(bool reverse)
        {
            var left = new[] { new Pallet("a", "C"), new Pallet("1", "Z") };
            var right = new[] { new Pallet("X", "A"), new Pallet("0", "B"), new Pallet("2", "Z") };
            var stacks = reverse ? new[] { right, left } : new[] { left, right };
            Expect(Check(Feature.Pallets, Route, stacks), Verdict.Compatible, Outcome.Blocked, "Z", "X");
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(9, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        [TestCase(2, Verdict.Incompatible)]
        public void FitGatesOperation(int flags, Verdict expected)
        {
            Feature? declared = flags == -1 ? (Feature?)null : (Feature)flags;
            Expect(Check(declared, null, null), expected, null);
        }

        [Test]
        public void RejectsMalformedRouteAndStacks()
        {
            var stacks = new[] { new[] { new Pallet("1", "Z") } };
            foreach (var route in new[] { null, new string[0], new[] { "Z", "Z" }, new[] { "Z", " " } })
                Expect(Check(Feature.Pallets, route, stacks), Verdict.Compatible, Outcome.InvalidData);
            Expect(Check(Feature.Pallets, Route, null), Verdict.Compatible, Outcome.InvalidData);
            Expect(Check(Feature.Pallets, Route, new Pallet[0][]), Verdict.Compatible, Outcome.InvalidData);
            Expect(Check(Feature.Pallets, Route, new Pallet[1][]), Verdict.Compatible, Outcome.InvalidData);
        }

        [TestCase("1", "A")]
        [TestCase(" ", "A")]
        [TestCase(null, "A")]
        [TestCase("3", null)]
        [TestCase("3", "z")]
        public void InvalidManifestTakesPriorityOverBlockage(string id, string stop)
        {
            var stacks = new[]
            {
                new[] { new Pallet("1", "C"), new Pallet("2", "Z") },
                new[] { new Pallet(id, stop) }
            };
            Expect(Check(Feature.Pallets, Route, stacks), Verdict.Compatible, Outcome.InvalidData);
        }
    }
}
