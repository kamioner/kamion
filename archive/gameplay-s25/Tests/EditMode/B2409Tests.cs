using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.RailDiversion;
using Feature = Game.Gameplay.CargoFit.Feature;

namespace Game.Tests.EditMode
{
    public class B2409Tests
    {
        // WORKING_VALUE: fictional distances, IDs and simulation minutes.
        static readonly Change[] History =
        {
            new Change("old", "R", "West", 10, 800),
            new Change("b", "R", "South", 15, 700),
            new Change("a", "R", "East", 15, 450),
            new Change("other", "r", "North", 18, 300),
            new Change("proposal", "R", "North", null, 200),
            new Change("later", "R", "West", 20, 100)
        };

        [Test]
        public void LatestConfirmationWinsByOrdinalId()
        {
            var result = Resolve("R", 600, 10, 20, History, Feature.Pallets);
            Assert.AreEqual(Outcome.Applied, result.Status);
            Assert.AreEqual("a", result.Selected.Value.Id);
            Assert.AreEqual("East", result.Selected.Value.TerminalId);
            Assert.AreEqual(-150L, result.DeltaMeters);
            var first = Resolve("R", 600, 10, 15, History, Feature.Pallets);
            Assert.AreEqual(200L, first.DeltaMeters);
        }

        [Test]
        public void RefusalAndMissingDataAreDistinctFromNoMatch()
        {
            var unknown = Resolve("R", 600, 10, 20, History, null);
            Assert.AreEqual(Outcome.Unknown, unknown.Status);
            Assert.AreEqual(null, unknown.DeltaMeters);
            var refused = Resolve("R", 600, 10, 20, History, Feature.None);
            Assert.AreEqual(Outcome.Incompatible, refused.Status);
            Assert.AreEqual(null, refused.Selected);
            var empty = Resolve("R", 600, 16, 20, History, Feature.Pallets);
            Assert.AreEqual(Outcome.NoSolution, empty.Status);
            Assert.AreEqual(null, empty.DeltaMeters);
        }

        [Test]
        public void RejectsInconsistentInputsAndHandlesLargeDistances()
        {
            Assert.AreEqual(Outcome.InvalidInput, Resolve("R", 600, 10, 10, History, Feature.Pallets).Status);
            Assert.AreEqual(Outcome.InvalidInput, Resolve("R", -1, 10, 20, History, Feature.Pallets).Status);
            var duplicates = new[] { History[0], History[0] };
            Assert.AreEqual(Outcome.InvalidInput, Resolve("R", 600, 10, 20, duplicates, Feature.Pallets).Status);
            var zero = new[] { new Change("z", "R", "East", 10, 0) };
            Assert.AreEqual(-long.MaxValue, Resolve("R", long.MaxValue, 10, 20, zero, Feature.Pallets).DeltaMeters);
        }
    }
}
