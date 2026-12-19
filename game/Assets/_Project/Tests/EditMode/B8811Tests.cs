using NUnit.Framework;
using Game.Gameplay;
using static Game.Gameplay.ReliefMapReturn;

namespace Game.Tests
{
    // WORKING_VALUE: fictional inventories and movement logs.
    public class B8811Tests
    {
        private const CargoFit.Feature Pallets = CargoFit.Feature.Pallets;
        private static Result Run(params Move[] moves) =>
            Replay(Pallets, new[] { "2", "10", "3", "4", "5" }, new[] { "a", "Z" }, moves);

        [Test]
        public void RoundTripEndsAtBase()
        {
            var result = Run(new Move("2", Action.Load), new Move("2", Action.Issue, "Z"),
                new Move("2", Action.Collect, "Z"), new Move("2", Action.Return));
            Assert.AreEqual(CargoFit.Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Complete, result.Status);
            Assert.AreEqual(null, result.Index);
            Assert.AreEqual(0, result.InTruck.Count);
            Assert.AreEqual(0, result.AtSchools.Count);
        }

        [Test]
        public void WrongSchoolStopsBeforeLaterErrors()
        {
            var result = Run(new Move("2", Action.Load), new Move("2", Action.Issue, "Z"),
                new Move("2", Action.Collect, "a"), new Move("3", Action.Return), default);
            Assert.AreEqual(Outcome.IllegalMove, result.Status);
            Assert.AreEqual(2, result.Index);
            Assert.AreEqual(0, result.AtSchools.Count);
        }

        [Test]
        public void RequiresCorrectOrigin()
        {
            Assert.AreEqual(Outcome.IllegalMove, Run(new Move("2", Action.Issue, "Z")).Status);
            Assert.AreEqual(0, Run(new Move("2", Action.Return)).Index);
            var load = new Move("2", Action.Load);
            Assert.AreEqual(1, Run(load, load).Index);
            Assert.AreEqual(Outcome.IllegalMove, Run(load, new Move("2", Action.Issue, "a"),
                new Move("2", Action.Return)).Status);
            Assert.AreEqual(Outcome.Complete, Run(load, new Move("2", Action.Return), load).Status);
        }

        [Test]
        public void RejectsMalformedCatalogsAndReferences()
        {
            var ids = new[] { "2" };
            var empty = new Move[0];
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, null, ids, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, ids, ids, null).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, ids, new[] { " " }, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Replay(Pallets, new[] { "2", "2" }, ids, empty).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new Move("6", Action.Load)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new Move("2", (Action)99)).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new Move("2", Action.Load, "a")).Status);
            Assert.AreEqual(Outcome.InvalidData, Run(new Move("2", Action.Issue)).Status);
            var bad = Run(new Move("2", Action.Load), new Move("2", Action.Issue, "A"));
            Assert.AreEqual(Outcome.InvalidData, bad.Status);
            Assert.AreEqual(1, bad.Index);
        }

        [Test]
        public void CargoFitPrecedesValidation()
        {
            var unknown = Replay(null, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Unknown, unknown.Fit);
            Assert.AreEqual(Outcome.Skipped, unknown.Status);
            var incompatible = Replay(CargoFit.Feature.None, null, null, null);
            Assert.AreEqual(CargoFit.Verdict.Incompatible, incompatible.Fit);
            Assert.AreEqual(Outcome.Skipped, incompatible.Status);
            Assert.AreEqual(null, incompatible.Index);
        }

        [Test]
        public void ReplaysSameInputInOrdinalOrder()
        {
            var moves = new[] {
                new Move("2", Action.Load), new Move("2", Action.Issue, "a"),
                new Move("10", Action.Load), new Move("10", Action.Issue, "a"),
                new Move("3", Action.Load), new Move("3", Action.Issue, "Z"),
                new Move("5", Action.Load), new Move("4", Action.Load),
                new Move("4", Action.Issue, "Z"), new Move("4", Action.Collect, "Z")
            };
            var original = (Move[])moves.Clone();
            for (int i = 0; i < 2; i++)
            {
                var result = Run(moves);
                Assert.AreEqual(Outcome.Complete, result.Status);
                CollectionAssert.AreEqual(new[] { "4", "5" }, result.InTruck);
                CollectionAssert.AreEqual(new[] { "Z", "a" }, result.AtSchools.Keys);
                CollectionAssert.AreEqual(new[] { "10", "2" }, result.AtSchools["a"]);
                CollectionAssert.AreEqual(new[] { "3" }, result.AtSchools["Z"]);
                CollectionAssert.AreEqual(original, moves);
            }
        }
    }
}
