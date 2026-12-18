using Game.Gameplay;
using NUnit.Framework;
using static Game.Gameplay.LinenDoorAccess;
using static Game.Gameplay.CargoFit;

namespace Game.Tests.EditMode
{
    // WORKING_VALUE: synthetic loads and itineraries.
    public class B3706Tests
    {
        const Feature Truck = Feature.Pallets;

        [Test]
        public void RestoresOrderAndCountsEachBlockerOncePerVisit()
        {
            var row = new[] { new Pallet("1", "B"), new Pallet("2", "A"),
                new Pallet("3", "C"), new Pallet("4", "A"), new Pallet("5", "D") };
            var stops = new[] { "A", "A", "C", "B", "D" };
            var before = (Pallet[])row.Clone();
            var result = Evaluate(row, stops, Truck | Feature.Refrigeration);
            Assert.AreEqual(Verdict.Compatible, result.Fit);
            Assert.AreEqual(Outcome.Success, result.Status);
            CollectionAssert.AreEqual(new[] { 2, 0, 1, 0, 0 }, result.TemporaryRemovalsByStop);
            Assert.AreEqual(3L, result.Total);
            CollectionAssert.AreEqual(before, row);
            CollectionAssert.AreEqual(new[] { "A", "A", "C", "B", "D" }, stops);
        }

        [Test]
        public void EmptyRouteAndEmptyVisit()
        {
            Assert.AreEqual(0L, Evaluate(new Pallet[0], new string[0], Truck).Total);
            CollectionAssert.AreEqual(new[] { 0 },
                Evaluate(new Pallet[0], new[] { "A" }, Truck).TemporaryRemovalsByStop);
        }

        [Test]
        public void OrdinalIdsAndSingleBlockerForTwoPallets()
        {
            var row = new[] { new Pallet("p", "a"), new Pallet("P", "A"), new Pallet("q", "A") };
            CollectionAssert.AreEqual(new[] { 1, 0 },
                Evaluate(row, new[] { "A", "a" }, Truck).TemporaryRemovalsByStop);
        }

        [Test]
        public void MissingVisitHasNoPartialResult()
        {
            var result = Evaluate(new[] { new Pallet("1", "A"), new Pallet("2", "B") },
                new[] { "A" }, Truck);
            Assert.AreEqual(Outcome.Infeasible, result.Status);
            Assert.IsNull(result.Total);
            Assert.IsEmpty(result.TemporaryRemovalsByStop);
        }

        [Test]
        public void RejectsInvalidDefinitionsAndEvents()
        {
            var stops = new[] { "A" };
            Assert.AreEqual(Outcome.InvalidData, Evaluate(null, stops, Truck).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(new Pallet[0], null, Truck).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(new Pallet[0], new[] { " " }, Truck).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(new[] { new Pallet("", "A") }, stops, Truck).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(new[] { new Pallet("1", null) }, stops, Truck).Status);
            Assert.AreEqual(Outcome.InvalidData, Evaluate(new[] { new Pallet("1", "B"),
                new Pallet("1", "A") }, stops, Truck).Status);
        }

        [TestCase(-1, Verdict.Unknown)]
        [TestCase(8, Verdict.Unknown)]
        [TestCase(0, Verdict.Incompatible)]
        public void FitPrecedesInputInspection(int declaration, Verdict expected)
        {
            Feature? declared = declaration == -1 ? (Feature?)null : (Feature)declaration;
            var result = Evaluate(null, null, declared);
            Assert.AreEqual(expected, result.Fit);
            Assert.AreEqual(Outcome.NotEvaluated, result.Status);
            Assert.IsNull(result.Total);
            Assert.IsEmpty(result.TemporaryRemovalsByStop);
        }
    }
}
